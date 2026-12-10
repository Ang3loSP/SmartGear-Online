// ============================================================================
// SmartGear Online — Admin Dashboard Chart (Admin/Dashboard)
// ============================================================================

var revenueChart = null;

function parseDailyRevenue(canvas) {
    if (window.__dailyRevenue && Array.isArray(window.__dailyRevenue)) {
        return window.__dailyRevenue;
    }
    if (!canvas || !canvas.dataset.dailyRevenue) {
        return [];
    }
    try {
        var parsed = JSON.parse(canvas.dataset.dailyRevenue);
        window.__dailyRevenue = Array.isArray(parsed) ? parsed : [];
        return window.__dailyRevenue;
    } catch (e) {
        console.error('Failed to parse daily revenue dataset:', e);
        return [];
    }
}

function filterByPeriod(period) {
    var buttons = document.querySelectorAll('.tf-btn');
    buttons.forEach(function (btn) {
        btn.classList.remove('active');
        if (btn.textContent.toLowerCase().indexOf(period) !== -1) {
            btn.classList.add('active');
        }
    });

    var chartTitle = document.querySelector('.sg-chart-header .sg-panel-title');
    if (chartTitle) {
        chartTitle.textContent = period === 'quarter'
            ? 'Revenue & Order Velocity — This Quarter'
            : period === 'year'
                ? 'Revenue & Order Velocity — This Year'
                : 'Revenue & Order Velocity — This Month';
    }

    var canvas = document.getElementById('revenueChart');
    var data = parseDailyRevenue(canvas);
    if (data.length) {
        updateChartData(data);
    }
}

function updateChartData(dailyRevenue) {
    var canvas = document.getElementById('revenueChart');
    if (!canvas || typeof Chart === 'undefined') return;

    var labels = dailyRevenue.map(function (d) { return d.dateLabel || d.DateLabel || ''; });
    var values = dailyRevenue.map(function (d) { return parseFloat(d.revenue !== undefined ? d.revenue : d.Revenue) || 0; });
    var orderCounts = dailyRevenue.map(function (d) { return parseInt(d.orderCount !== undefined ? d.orderCount : d.OrderCount, 10) || 0; });

    if (revenueChart) {
        revenueChart.destroy();
    }

    revenueChart = new Chart(canvas.getContext('2d'), {
        type: 'bar',
        data: {
            labels: labels,
            datasets: [
                {
                    label: 'Revenue (ZAR)',
                    data: values,
                    backgroundColor: 'rgba(204, 255, 0, 0.72)',
                    borderColor: '#CCFF00',
                    borderWidth: 1,
                    borderRadius: 4,
                    yAxisID: 'y'
                },
                {
                    label: 'Orders',
                    data: orderCounts,
                    type: 'line',
                    borderColor: '#3B82F6',
                    backgroundColor: 'rgba(59, 130, 246, 0.16)',
                    pointBackgroundColor: '#3B82F6',
                    pointRadius: 3,
                    tension: 0.35,
                    yAxisID: 'y1'
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            interaction: {
                mode: 'index',
                intersect: false
            },
            scales: {
                x: {
                    ticks: { color: '#A1A1AA', font: { size: 11 } },
                    grid: { color: 'rgba(255, 255, 255, 0.06)' }
                },
                y: {
                    beginAtZero: true,
                    ticks: { color: '#A1A1AA', font: { size: 11 } },
                    grid: { color: 'rgba(255, 255, 255, 0.08)' },
                    title: { display: true, text: 'Revenue (ZAR)', color: '#A1A1AA', font: { size: 11 } }
                },
                y1: {
                    beginAtZero: true,
                    position: 'right',
                    ticks: { color: '#A1A1AA', font: { size: 11 }, precision: 0 },
                    grid: { drawOnChartArea: false },
                    title: { display: true, text: 'Orders', color: '#A1A1AA', font: { size: 11 } }
                }
            },
            plugins: {
                legend: { display: false }
            }
        }
    });
}

document.addEventListener('DOMContentLoaded', function () {
    var canvas = document.getElementById('revenueChart');
    if (canvas) {
        var data = parseDailyRevenue(canvas);
        updateChartData(data);
    }
});