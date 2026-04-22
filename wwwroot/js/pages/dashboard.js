class Dashboard {
    constructor() {
        this.dailyEquipmentChart = null;
        this.readinessChart = null;
        this.dailyChart = null;
    }

    init() {
        this.renderDailyEquipmentBar();
        this.renderReadinessRadial();
        this.getSummaryReports();
    }

    getLastNDates(days) {
        const result = [];
        const today = new Date();

        for (let i = days - 1; i >= 0; i--) {
            const d = new Date(today);
            d.setDate(today.getDate() - i);

            result.push({
                key: d.toISOString().split('T')[0],
                label: this.formatDate(d)
            });
        }

        return result;
    }

    formatDate(dateInput) {
        const d = new Date(dateInput);

        const day = String(d.getDate()).padStart(2, '0');
        const month = String(d.getMonth() + 1).padStart(2, '0');

        return `${day}/${month}`;
    }

    renderDailyEquipmentBar(dailyReadyData = [], days = 7) {
        const dateMap = {};

        dailyReadyData.forEach(x => {
            dateMap[x.infoDate] = x.total;
        });

        const lastDates = this.getLastNDates(days);

        const categories = [];
        const data = [];

        lastDates.forEach(d => {
            categories.push(d.label);
            data.push(dateMap[d.key] ?? 0);
        });

        const maxValue = Math.max(...data, 0);

        const yMax = maxValue <= 10
            ? 10
            : Math.ceil(maxValue / 10) * 10;

        const intervalCount = 5;
        const stepSize = yMax / intervalCount;

        const options = {
            chart: {
                type: 'bar',
                height: 428,
                toolbar: { show: false }
            },
            series: [{
                name: 'Equipment Ready',
                data: data
            }],
            xaxis: {
                categories: categories
            },
            yaxis: {
                min: 0,
                max: yMax,
                stepSize: stepSize,
                labels: {
                    formatter: val => Math.round(val)
                }
            },
            colors: ['#2ecc71'],
            plotOptions: {
                bar: {
                    borderRadius: 6,
                    columnWidth: '45%'
                }
            },
            dataLabels: { enabled: false }
        };

        this.dailyEquipmentChart = new ApexCharts(
            document.querySelector("#dailyBarEquipment"),
            options
        );

        this.dailyEquipmentChart.render();
    }

    renderReadinessRadial(mp) {
        const el = document.querySelector("#readinessRadial");
        if (!el) return;

        const all = mp?.summary?.all ?? 0;
        const ready = mp?.summary?.ready ?? 0;

        const readiness = all > 0
            ? +(ready / all * 100).toFixed(2)
            : 0;

        const options = {
            chart: {
                type: 'radialBar',
                height: 280
            },
            series: [readiness],
            colors: ['#2ecc71'],
            plotOptions: {
                radialBar: {
                    startAngle: -120,
                    endAngle: 120,
                    hollow: {
                        size: '65%'
                    },
                    track: {
                        background: '#e9ecef',
                        strokeWidth: '100%'
                    },
                    dataLabels: {
                        name: { show: false },
                        value: {
                            fontSize: '22px',
                            fontWeight: 600,
                            formatter: val => `${val}%`
                        }
                    }
                }
            },
            stroke: {
                lineCap: 'butt'
            }
        };

        if (this.readinessChart) {
            this.readinessChart.destroy();
        }

        this.readinessChart = new ApexCharts(el, options);
        this.readinessChart.render();

        setTimeout(() => {
            const valuePath = el.querySelector(
                '.apexcharts-radial-series path'
            );
            if (valuePath) {
                valuePath.style.strokeDasharray = '2,2';
            }
        }, 500);
    }

    renderDailyBar(dailyData = [], days = 7) {
        const dateMap = {};

        dailyData.forEach(x => {
            dateMap[x.infoDate] = x.total;
        });

        const lastDates = this.getLastNDates(days);

        const categories = [];
        const data = [];

        lastDates.forEach(d => {
            categories.push(d.label);
            data.push(dateMap[d.key] ?? 0);
        });

        const maxValue = Math.max(...data, 0);

        const yMax = maxValue <= 10
            ? 10
            : Math.ceil(maxValue / 10) * 10;
        
        const intervalCount = 5;
        const stepSize = yMax / intervalCount;

        const options = {
            chart: {
                type: 'bar',
                height: 428,
                toolbar: { show: false }
            },
            series: [{
                name: 'Total Equipment',
                data: data
            }],
            xaxis: {
                categories: categories
            },
            yaxis: {
                min: 0,
                max: yMax,
                stepSize: stepSize,
                labels: {
                    formatter: val => Math.round(val)
                }
            },
            colors: ['#0d6efd'],
            plotOptions: {
                bar: {
                    borderRadius: 6,
                    columnWidth: '40%'
                }
            },
            dataLabels: { enabled: false }
        };

        this.dailyChart = new ApexCharts(
            document.querySelector("#dailyBar"),
            options
        );

        this.dailyChart.render();
    }

    updateReadiness(value) {
        this.readinessChart.updateSeries([value]);
    }

    getSummaryReports() {
        const self = this;
        $.ajax({
            url: "?handler=ReportSummary",
            type: "GET",
            success: function (res) {
                if(res.success){
                    
                    $("#mappingCount").text(res.mapping.summary.all || 0);
                    $("#mappingReadyCount").text(res.mapping.summary.ready || 0);
                    $("#mappingCheckCount").text(res.mapping.summary.check || 0);
                    $("#mappingOngoingCount").text(res.mapping.summary.onGoing || 0);

                    $("#runningCount").text(res.monitoring.summary.running || 0);
                    $("#notRunningCount").text(res.monitoring.summary.notRunning || 0);
                    $("#underRepairCount").text(res.monitoring.summary.underRepair || 0);
                    $("#idleCount").text(res.monitoring.summary.idle || 0);
                    self.renderDailyEquipmentBar(res.mapping.daily, 7);
                    self.renderDailyBar(res.monitoring.daily, 7);
                    self.renderReadinessRadial(res.mapping);
                    
                    $("#dashboard-skeleton").addClass("d-none");
                    $("#dashboard-content").removeClass("d-none");
                }else{
                    $("#dashboard-skeleton").addClass("d-none");
                    $("#dashboard-content").removeClass("d-none");
                }
            },
            error: function (err) {
                console.error("Failed to load Summary Monitoring", err);
            }
        });
    }
}

document.addEventListener("DOMContentLoaded", function () {
    const dashboard = new Dashboard();
    dashboard.init();
});
