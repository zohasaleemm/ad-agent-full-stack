// Chart.js helper called from C#: await JS.InvokeAsync<bool>("adCharts.render", ...)
window.adCharts = (function () {
    const charts = {};
    const palette = ['#6f42c1', '#0d6efd', '#20c997', '#fd7e14', '#dc3545',
                     '#ffc107', '#6610f2', '#198754', '#0dcaf0', '#d63384'];

    // type: "doughnut" | "pie" | "bar" | "horizontalBar" | "line"
    function render(canvasId, type, labels, values, title) {
        const canvas = document.getElementById(canvasId);
        if (!canvas || typeof Chart === 'undefined') return false;

        if (charts[canvasId]) charts[canvasId].destroy();

        const round = type === 'doughnut' || type === 'pie';
        const horizontal = type === 'horizontalBar';

        charts[canvasId] = new Chart(canvas, {
            type: horizontal ? 'bar' : type,
            data: {
                labels: labels,
                datasets: [{
                    label: title || '',
                    data: values,
                    backgroundColor: round ? palette.slice(0, values.length) : '#6f42c1',
                    borderColor: '#ffffff',
                    borderWidth: round ? 2 : 0,
                    borderRadius: round ? 0 : 6
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                indexAxis: horizontal ? 'y' : 'x',
                plugins: {
                    legend: { display: round, position: 'bottom' }
                },
                scales: round ? {} : {
                    x: { beginAtZero: true, ticks: { precision: 0 } },
                    y: { beginAtZero: true, ticks: { precision: 0 } }
                }
            }
        });
        return true;
    }

    return { render: render };
})();
