// Google Maps helpers called from C# through IJSRuntime (campaign form, campaign details, locations).
// Every function returns false (instead of throwing) when the map cannot be shown,
// so the Razor screen can switch to the manual latitude/longitude fallback.
window.adMaps = (function () {
    const DEFAULT_CENTER = { lat: 33.6844, lng: 73.0479 }; // Islamabad
    const maps = {};          // elementId -> { map, element, marker, markers, dotNetRef }
    let loadPromise = null;
    let authFailed = false;

    // Google calls this global function when the API key is invalid or not allowed.
    window.gm_authFailure = function () {
        authFailed = true;
        Object.values(maps).forEach(function (m) {
            if (m.dotNetRef) {
                m.dotNetRef.invokeMethodAsync('OnMapFailed').catch(function () { });
            }
        });
    };

    function isUsableKey(apiKey) {
        return !!apiKey && apiKey.trim() !== '' && !apiKey.startsWith('PUT-YOUR');
    }

    // Loads the Google Maps JavaScript API once. Resolves to true when google.maps is ready.
    function load(apiKey) {
        if (!isUsableKey(apiKey) || authFailed) return Promise.resolve(false);
        if (window.google && window.google.maps && window.google.maps.Map) return Promise.resolve(true);
        if (loadPromise) return loadPromise;

        loadPromise = new Promise(function (resolve) {
            window.__adMapsReady = function () { resolve(true); };
            const script = document.createElement('script');
            script.src = 'https://maps.googleapis.com/maps/api/js?key=' + encodeURIComponent(apiKey) +
                '&libraries=places&callback=__adMapsReady&v=weekly';
            script.async = true;
            script.onerror = function () {
                loadPromise = null; // allow a retry later (e.g. no internet)
                resolve(false);
            };
            document.head.appendChild(script);
            // Give up after 15 seconds so the screen does not wait forever.
            setTimeout(function () { resolve(false); }, 15000);
        });
        return loadPromise;
    }

    // Creates (or reuses) a map inside the element. Blazor may replace the element, so check it.
    function getMap(elementId, center, zoom) {
        const element = document.getElementById(elementId);
        if (!element) return null;

        const existing = maps[elementId];
        if (existing && existing.element === element) return existing;

        const map = new google.maps.Map(element, {
            center: center,
            zoom: zoom,
            mapTypeControl: false,
            streetViewControl: false,
            fullscreenControl: true
        });
        const entry = { map: map, element: element, marker: null, markers: [], dotNetRef: null };
        maps[elementId] = entry;
        return entry;
    }

    function hasPoint(lat, lng) {
        return typeof lat === 'number' && typeof lng === 'number' && !(lat === 0 && lng === 0);
    }

    function round6(n) { return Math.round(n * 1e6) / 1e6; }

    // Turns a geocoder result into { name, city }.
    function describe(result) {
        if (!result) return { name: '', city: '' };
        let city = '';
        const find = function (type) {
            const c = result.address_components.find(function (a) { return a.types.indexOf(type) >= 0; });
            return c ? c.long_name : '';
        };
        city = find('locality') || find('administrative_area_level_2') || find('administrative_area_level_1');
        // Use the first two parts of the address as a short name, e.g. "F-7 Markaz, Islamabad".
        const parts = (result.formatted_address || '').split(',').map(function (p) { return p.trim(); });
        let name = parts.slice(0, 2).join(', ');
        if (name.length > 200) name = name.substring(0, 200);
        return { name: name, city: city };
    }

    // Map with a search box; clicking or dragging places ONE marker and reports it to C#:
    // dotNetRef.invokeMethodAsync("OnLocationPicked", lat, lng, name, city)
    async function initPicker(elementId, apiKey, lat, lng, dotNetRef) {
        try {
            if (!(await load(apiKey))) return false;

            const start = hasPoint(lat, lng) ? { lat: lat, lng: lng } : DEFAULT_CENTER;
            const entry = getMap(elementId, start, hasPoint(lat, lng) ? 14 : 11);
            if (!entry) return false;
            entry.dotNetRef = dotNetRef;
            if (entry.pickerReady) {
                setPoint(elementId, lat, lng);
                return true;
            }
            entry.pickerReady = true;

            const map = entry.map;
            const geocoder = new google.maps.Geocoder();

            const placeMarker = function (position) {
                if (!entry.marker) {
                    entry.marker = new google.maps.Marker({ map: map, position: position, draggable: true });
                    entry.marker.addListener('dragend', function (e) { report(e.latLng); });
                } else {
                    entry.marker.setPosition(position);
                }
            };

            const report = function (latLng, knownName) {
                const pLat = round6(latLng.lat());
                const pLng = round6(latLng.lng());
                geocoder.geocode({ location: latLng }, function (results, status) {
                    const info = status === 'OK' ? describe(results[0]) : { name: '', city: '' };
                    const name = knownName || info.name || ('Pinned location ' + pLat + ', ' + pLng);
                    if (entry.dotNetRef) {
                        entry.dotNetRef.invokeMethodAsync('OnLocationPicked', pLat, pLng, name, info.city || '')
                            .catch(function () { });
                    }
                });
            };
            entry.placeMarker = placeMarker;

            if (hasPoint(lat, lng)) placeMarker(start);

            map.addListener('click', function (e) {
                placeMarker(e.latLng);
                report(e.latLng);
            });

            // Search box drawn on top of the map. Uses the Geocoding API, so it works with any key
            // that has Geocoding enabled (the old Places SearchBox is not available to new keys).
            const box = document.createElement('div');
            box.style.cssText = 'margin:10px;display:flex;gap:4px;width:min(360px,70%);';
            const input = document.createElement('input');
            input.type = 'text';
            input.placeholder = 'Search a place, e.g. Centaurus Mall Islamabad';
            input.className = 'form-control form-control-sm shadow-sm';
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'btn btn-sm btn-primary shadow-sm';
            button.innerHTML = '<i class="bi bi-search"></i>';
            box.appendChild(input);
            box.appendChild(button);
            map.controls[google.maps.ControlPosition.TOP_LEFT].push(box);

            const search = function () {
                const text = input.value.trim();
                if (!text) return;
                geocoder.geocode({ address: text, region: 'pk' }, function (results, status) {
                    if (status !== 'OK' || !results.length) {
                        input.classList.add('is-invalid');
                        return;
                    }
                    input.classList.remove('is-invalid');
                    const loc = results[0].geometry.location;
                    map.setCenter(loc);
                    map.setZoom(15);
                    placeMarker(loc);
                    report(loc);
                });
            };
            button.addEventListener('click', search);
            input.addEventListener('keydown', function (e) {
                if (e.key === 'Enter') {
                    e.preventDefault(); // do not submit the surrounding Blazor form
                    search();
                }
            });

            return !authFailed;
        } catch (e) {
            console.error('adMaps.initPicker failed', e);
            return false;
        }
    }

    // Moves the picker marker when the user types latitude/longitude by hand.
    function setPoint(elementId, lat, lng) {
        try {
            const entry = maps[elementId];
            if (!entry || !entry.placeMarker || !hasPoint(lat, lng)) return false;
            const pos = { lat: lat, lng: lng };
            entry.placeMarker(pos);
            entry.map.setCenter(pos);
            return true;
        } catch (e) {
            return false;
        }
    }

    // Map with one marker per location [{ name, city, latitude, longitude }], fitted to show them all.
    async function showMarkers(elementId, apiKey, locations, dotNetRef) {
        try {
            if (!(await load(apiKey))) return false;
            const entry = getMap(elementId, DEFAULT_CENTER, 11);
            if (!entry) return false;
            if (dotNetRef) entry.dotNetRef = dotNetRef;

            entry.markers.forEach(function (m) { m.setMap(null); });
            entry.markers = [];

            const list = (locations || []).filter(function (l) { return hasPoint(l.latitude, l.longitude); });
            if (list.length === 0) {
                entry.map.setCenter(DEFAULT_CENTER);
                entry.map.setZoom(11);
                return !authFailed;
            }

            const info = new google.maps.InfoWindow();
            const bounds = new google.maps.LatLngBounds();
            list.forEach(function (l) {
                const pos = { lat: l.latitude, lng: l.longitude };
                const marker = new google.maps.Marker({ map: entry.map, position: pos, title: l.name });
                marker.addListener('click', function () {
                    const div = document.createElement('div');
                    const b = document.createElement('strong');
                    b.textContent = l.name;
                    div.appendChild(b);
                    if (l.city) {
                        div.appendChild(document.createElement('br'));
                        div.appendChild(document.createTextNode(l.city));
                    }
                    info.setContent(div);
                    info.open({ map: entry.map, anchor: marker });
                });
                entry.markers.push(marker);
                bounds.extend(pos);
            });

            if (list.length === 1) {
                entry.map.setCenter({ lat: list[0].latitude, lng: list[0].longitude });
                entry.map.setZoom(14);
            } else {
                entry.map.fitBounds(bounds, 40);
            }
            return !authFailed;
        } catch (e) {
            console.error('adMaps.showMarkers failed', e);
            return false;
        }
    }

    // Forget a map when its screen closes (the C# side disposes its DotNetObjectReference).
    function dispose(elementId) {
        delete maps[elementId];
        return true;
    }

    return {
        load: load,
        initPicker: initPicker,
        setPoint: setPoint,
        showMarkers: showMarkers,
        dispose: dispose
    };
})();
