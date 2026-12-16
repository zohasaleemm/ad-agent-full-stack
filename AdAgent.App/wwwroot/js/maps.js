// Map helpers called from C# through IJSRuntime (campaign form, campaign details, locations).
// Uses Google Maps when a valid API key is set; otherwise (no key, load error or key rejected)
// it falls back to OpenStreetMap through Leaflet + Nominatim, which need no key.
// Every function returns false (instead of throwing) only when no map at all can be shown,
// so the Razor screen can switch to manual latitude/longitude inputs.
window.adMaps = (function () {
    const DEFAULT_CENTER = { lat: 33.6844, lng: 73.0479 }; // Islamabad
    const LEAFLET = 'https://unpkg.com/leaflet@1.9.4/dist/';
    const NOMINATIM = 'https://nominatim.openstreetmap.org/';
    const maps = {};          // elementId -> map entry
    let googlePromise = null;
    let leafletPromise = null;
    let googleFailed = false;

    // ---------- loading ----------

    function isUsableKey(apiKey) {
        return !!apiKey && apiKey.trim() !== '' && !apiKey.startsWith('PUT-YOUR');
    }

    function loadGoogle(apiKey) {
        if (!isUsableKey(apiKey) || googleFailed) return Promise.resolve(false);
        if (window.google && window.google.maps && window.google.maps.Map) return Promise.resolve(true);
        if (googlePromise) return googlePromise;

        googlePromise = new Promise(function (resolve) {
            window.__adMapsReady = function () { resolve(true); };
            const script = document.createElement('script');
            script.src = 'https://maps.googleapis.com/maps/api/js?key=' + encodeURIComponent(apiKey) +
                '&callback=__adMapsReady&v=weekly';
            script.async = true;
            script.onerror = function () { googleFailed = true; resolve(false); };
            document.head.appendChild(script);
            setTimeout(function () { resolve(false); }, 15000);
        });
        return googlePromise;
    }

    function loadLeaflet() {
        if (window.L && window.L.map) return Promise.resolve(true);
        if (leafletPromise) return leafletPromise;

        leafletPromise = new Promise(function (resolve) {
            const css = document.createElement('link');
            css.rel = 'stylesheet';
            css.href = LEAFLET + 'leaflet.css';
            document.head.appendChild(css);

            const script = document.createElement('script');
            script.src = LEAFLET + 'leaflet.js';
            script.onload = function () {
                L.Icon.Default.imagePath = LEAFLET + 'images/';
                resolve(true);
            };
            script.onerror = function () { leafletPromise = null; resolve(false); };
            document.head.appendChild(script);
            setTimeout(function () { resolve(!!window.L); }, 15000);
        });
        return leafletPromise;
    }

    // Picks the provider: 'google', 'leaflet' or null (no map possible).
    async function provider(apiKey) {
        if (await loadGoogle(apiKey)) return 'google';
        if (await loadLeaflet()) return 'leaflet';
        return null;
    }

    // Google calls this global function when the API key is invalid or billing is not enabled.
    // Every Google map on screen is rebuilt with OpenStreetMap.
    window.gm_authFailure = function () {
        googleFailed = true;
        Object.keys(maps).forEach(function (id) {
            const entry = maps[id];
            if (entry.provider !== 'google') return;
            delete maps[id];
            const el = document.getElementById(id);
            if (el) el.innerHTML = '';
            const retry = entry.kind === 'picker'
                ? initPicker(id, null, entry.args.lat, entry.args.lng, entry.dotNetRef)
                : showMarkers(id, null, entry.args.locations, entry.dotNetRef);
            retry.then(function (ok) {
                if (!ok && entry.dotNetRef) entry.dotNetRef.invokeMethodAsync('OnMapFailed').catch(function () { });
            });
        });
    };

    // ---------- helpers ----------

    function hasPoint(lat, lng) {
        return typeof lat === 'number' && typeof lng === 'number' && !(lat === 0 && lng === 0);
    }

    function round6(n) { return Math.round(n * 1e6) / 1e6; }

    function shortName(address) {
        const parts = (address || '').split(',').map(function (p) { return p.trim(); }).filter(Boolean);
        let name = parts.slice(0, 2).join(', ');
        return name.length > 200 ? name.substring(0, 200) : name;
    }

    function notify(entry, lat, lng, name, city) {
        if (!entry.dotNetRef) return;
        lat = round6(lat);
        lng = round6(lng);
        entry.dotNetRef.invokeMethodAsync('OnLocationPicked', lat, lng,
            name || ('Pinned location ' + lat + ', ' + lng), city || '').catch(function () { });
    }

    // Returns the existing entry if it still belongs to the same element (Blazor may replace it).
    function existing(elementId, element) {
        const e = maps[elementId];
        return e && e.element === element ? e : null;
    }

    function searchBox(onSearch) {
        const box = document.createElement('div');
        box.style.cssText = 'margin:10px;display:flex;gap:4px;width:min(360px,70vw);';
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

        const run = function () {
            const text = input.value.trim();
            if (!text) return;
            onSearch(text, function (found) { input.classList.toggle('is-invalid', !found); });
        };
        button.addEventListener('click', run);
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') {
                e.preventDefault(); // do not submit the surrounding Blazor form
                run();
            }
        });
        return box;
    }

    // ---------- Nominatim (OpenStreetMap geocoding, no key) ----------

    function osmCity(a) {
        a = a || {};
        return a.city || a.town || a.village || a.county || a.state_district || a.state || '';
    }

    async function osmReverse(lat, lng) {
        try {
            const r = await fetch(NOMINATIM + 'reverse?format=jsonv2&accept-language=en&lat=' + lat + '&lon=' + lng);
            const d = await r.json();
            return { name: d.name || shortName(d.display_name), city: osmCity(d.address) };
        } catch (e) {
            return { name: '', city: '' };
        }
    }

    async function osmSearch(text) {
        try {
            const r = await fetch(NOMINATIM + 'search?format=jsonv2&addressdetails=1&accept-language=en&limit=1&countrycodes=pk&q=' +
                encodeURIComponent(text));
            const list = await r.json();
            if (!list.length) return null;
            const d = list[0];
            return { lat: parseFloat(d.lat), lng: parseFloat(d.lon), name: d.name || shortName(d.display_name), city: osmCity(d.address) };
        } catch (e) {
            return null;
        }
    }

    // ---------- Google implementation ----------

    function googleCity(result) {
        const find = function (type) {
            const c = result.address_components.find(function (a) { return a.types.indexOf(type) >= 0; });
            return c ? c.long_name : '';
        };
        return find('locality') || find('administrative_area_level_2') || find('administrative_area_level_1');
    }

    function googleMap(element, center, zoom) {
        return new google.maps.Map(element, {
            center: center, zoom: zoom,
            mapTypeControl: false, streetViewControl: false, fullscreenControl: true
        });
    }

    function googlePicker(element, start, zoom, entry) {
        const map = googleMap(element, start, zoom);
        const geocoder = new google.maps.Geocoder();
        entry.map = map;

        const report = function (latLng) {
            geocoder.geocode({ location: latLng }, function (results, status) {
                const ok = status === 'OK' && results.length;
                notify(entry, latLng.lat(), latLng.lng(),
                    ok ? shortName(results[0].formatted_address) : '', ok ? googleCity(results[0]) : '');
            });
        };
        entry.place = function (pos) {
            if (!entry.marker) {
                entry.marker = new google.maps.Marker({ map: map, position: pos, draggable: true });
                entry.marker.addListener('dragend', function (e) { report(e.latLng); });
            } else {
                entry.marker.setPosition(pos);
            }
        };
        entry.center = function (pos) { map.setCenter(pos); };

        map.addListener('click', function (e) { entry.place(e.latLng); report(e.latLng); });
        map.controls[google.maps.ControlPosition.TOP_LEFT].push(searchBox(function (text, done) {
            geocoder.geocode({ address: text, region: 'pk' }, function (results, status) {
                const ok = status === 'OK' && results.length;
                done(ok);
                if (!ok) return;
                const loc = results[0].geometry.location;
                map.setCenter(loc);
                map.setZoom(15);
                entry.place(loc);
                report(loc);
            });
        }));
    }

    function googleMarkers(entry, list) {
        if (!entry.map) entry.map = googleMap(entry.element, DEFAULT_CENTER, 11);
        (entry.markers || []).forEach(function (m) { m.setMap(null); });
        entry.markers = [];
        const info = new google.maps.InfoWindow();
        const bounds = new google.maps.LatLngBounds();
        list.forEach(function (l) {
            const pos = { lat: l.latitude, lng: l.longitude };
            const marker = new google.maps.Marker({ map: entry.map, position: pos, title: l.name });
            marker.addListener('click', function () {
                info.setContent(popup(l));
                info.open({ map: entry.map, anchor: marker });
            });
            entry.markers.push(marker);
            bounds.extend(pos);
        });
        if (list.length === 0) { entry.map.setCenter(DEFAULT_CENTER); entry.map.setZoom(11); }
        else if (list.length === 1) { entry.map.setCenter({ lat: list[0].latitude, lng: list[0].longitude }); entry.map.setZoom(14); }
        else entry.map.fitBounds(bounds, 40);
    }

    // ---------- Leaflet (OpenStreetMap) implementation ----------

    function leafletMap(element, center, zoom) {
        const map = L.map(element).setView([center.lat, center.lng], zoom);
        L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
            maxZoom: 19,
            attribution: '&copy; OpenStreetMap contributors'
        }).addTo(map);
        // The element may have just appeared (e.g. in a modal): recompute its size.
        setTimeout(function () { map.invalidateSize(); }, 250);
        return map;
    }

    function leafletPicker(element, start, zoom, entry) {
        const map = leafletMap(element, start, zoom);
        entry.map = map;

        const report = async function (lat, lng, known) {
            const info = known || await osmReverse(lat, lng);
            notify(entry, lat, lng, info.name, info.city);
        };
        entry.place = function (pos) {
            if (!entry.marker) {
                entry.marker = L.marker([pos.lat, pos.lng], { draggable: true }).addTo(map);
                entry.marker.on('dragend', function () {
                    const p = entry.marker.getLatLng();
                    report(p.lat, p.lng);
                });
            } else {
                entry.marker.setLatLng([pos.lat, pos.lng]);
            }
        };
        entry.center = function (pos) { map.setView([pos.lat, pos.lng], map.getZoom()); };

        map.on('click', function (e) {
            entry.place({ lat: e.latlng.lat, lng: e.latlng.lng });
            report(e.latlng.lat, e.latlng.lng);
        });

        const Search = L.Control.extend({
            options: { position: 'topleft' },
            onAdd: function () {
                const box = searchBox(async function (text, done) {
                    const found = await osmSearch(text);
                    done(!!found);
                    if (!found) return;
                    map.setView([found.lat, found.lng], 15);
                    entry.place(found);
                    report(found.lat, found.lng, found);
                });
                L.DomEvent.disableClickPropagation(box);
                L.DomEvent.disableScrollPropagation(box);
                return box;
            }
        });
        new Search().addTo(map);
    }

    function leafletMarkers(entry, list) {
        if (!entry.map) entry.map = leafletMap(entry.element, DEFAULT_CENTER, 11);
        (entry.markers || []).forEach(function (m) { m.remove(); });
        entry.markers = [];
        list.forEach(function (l) {
            entry.markers.push(L.marker([l.latitude, l.longitude], { title: l.name })
                .bindPopup(popup(l)).addTo(entry.map));
        });
        if (list.length === 0) entry.map.setView([DEFAULT_CENTER.lat, DEFAULT_CENTER.lng], 11);
        else if (list.length === 1) entry.map.setView([list[0].latitude, list[0].longitude], 14);
        else entry.map.fitBounds(list.map(function (l) { return [l.latitude, l.longitude]; }), { padding: [40, 40] });
    }

    // Popup content built with DOM nodes (names come from users, so no innerHTML).
    function popup(l) {
        const div = document.createElement('div');
        const b = document.createElement('strong');
        b.textContent = l.name;
        div.appendChild(b);
        if (l.city) {
            div.appendChild(document.createElement('br'));
            div.appendChild(document.createTextNode(l.city));
        }
        return div;
    }

    // ---------- public API ----------

    // Map with a search box; clicking or dragging places ONE marker and reports it to C#:
    // dotNetRef.invokeMethodAsync("OnLocationPicked", lat, lng, name, city)
    async function initPicker(elementId, apiKey, lat, lng, dotNetRef) {
        try {
            const element = document.getElementById(elementId);
            if (!element) return false;

            const old = existing(elementId, element);
            if (old && old.kind === 'picker') {
                old.dotNetRef = dotNetRef;
                setPoint(elementId, lat, lng);
                return true;
            }

            const p = await provider(apiKey);
            if (!p) return false;

            const start = hasPoint(lat, lng) ? { lat: lat, lng: lng } : DEFAULT_CENTER;
            const zoom = hasPoint(lat, lng) ? 14 : 11;
            const entry = { provider: p, kind: 'picker', element: element, dotNetRef: dotNetRef, args: { lat: lat, lng: lng } };
            maps[elementId] = entry;

            if (p === 'google') googlePicker(element, start, zoom, entry);
            else leafletPicker(element, start, zoom, entry);

            if (hasPoint(lat, lng)) entry.place(start);
            return true;
        } catch (e) {
            console.error('adMaps.initPicker failed', e);
            return false;
        }
    }

    // Moves the picker marker when the user types latitude/longitude by hand.
    function setPoint(elementId, lat, lng) {
        try {
            const entry = maps[elementId];
            if (!entry || !entry.place || !hasPoint(lat, lng)) return false;
            entry.args = { lat: lat, lng: lng };
            entry.place({ lat: lat, lng: lng });
            entry.center({ lat: lat, lng: lng });
            return true;
        } catch (e) {
            return false;
        }
    }

    // Map with one marker per location [{ name, city, latitude, longitude }], fitted to show them all.
    async function showMarkers(elementId, apiKey, locations, dotNetRef) {
        try {
            const element = document.getElementById(elementId);
            if (!element) return false;

            let entry = existing(elementId, element);
            if (!entry) {
                const p = await provider(apiKey);
                if (!p) return false;
                entry = { provider: p, kind: 'markers', element: element, markers: [] };
                maps[elementId] = entry;
            }
            if (dotNetRef) entry.dotNetRef = dotNetRef;
            entry.args = { locations: locations };

            const list = (locations || []).filter(function (l) { return hasPoint(l.latitude, l.longitude); });
            if (entry.provider === 'google') googleMarkers(entry, list);
            else leafletMarkers(entry, list);
            return true;
        } catch (e) {
            console.error('adMaps.showMarkers failed', e);
            return false;
        }
    }

    // Forget a map when its screen or modal closes.
    function dispose(elementId) {
        const entry = maps[elementId];
        if (entry && entry.provider === 'leaflet' && entry.map) {
            try { entry.map.remove(); } catch (e) { }
        }
        delete maps[elementId];
        return true;
    }

    return {
        initPicker: initPicker,
        setPoint: setPoint,
        showMarkers: showMarkers,
        dispose: dispose
    };
})();
