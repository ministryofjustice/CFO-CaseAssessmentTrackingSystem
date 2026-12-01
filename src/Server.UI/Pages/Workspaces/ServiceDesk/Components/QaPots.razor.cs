using ApexCharts;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.QualityAssurance.Queries;
using Align = ApexCharts.Align;

namespace Cfo.Cats.Server.UI.Pages.Workspaces.ServiceDesk.Components;

public partial class QaPots
{
    private bool _loading;
    private int _enrolmentPqa;
    private int _enrolmentQa1;
    private int _enrolmentQa2;
    private int _enrolmentEscalation;
    private int _activityPqa;
    private int _activityQa1;
    private int _activityQa2;
    private int _activityEscalation;
    private List<QueueData> _enrolmentData = [];
    private List<QueueData> _activityData = [];

    [CascadingParameter(Name = "IsDarkMode")]
    public bool IsDarkMode { get; set; }

    private ApexChartOptions<QueueData> Options => new()
    {
        Chart = new Chart
        {
            Height = "100%",
            Stacked = false,
            Toolbar = new Toolbar
            {
                Show = true,
                Tools = new Tools
                {
                    Download = true,
                    Selection = false,
                    Zoom = false,
                    Zoomin = false,
                    Zoomout = false,
                    Pan = false,
                    Reset = false
                },
                Export = new ExportOptions
                {
                    Csv = new ExportCSV { Filename = "Inductions-Chart" },
                    Png = new ExportPng { Filename = "Inductions-Chart" },
                    Svg = new ExportSvg { Filename = "Inductions-Chart" }
                }
            },
        },
        Xaxis = new XAxis
        {
            Title = new AxisTitle
            {
                Text = "Queue Stage"
            },
            Categories = new List<string> { "PQA", "QA1", "QA2", "Escalation" }
        },
        Yaxis =
        [
            new YAxis
            {
                Title = new AxisTitle
                {
                    Text = "Number of Items"
                },
                Min = 0
            }
        ],
        Legend = new Legend
        {
            Show = true,
            ShowForSingleSeries = true,
            Position = LegendPosition.Top,
            HorizontalAlign = Align.Center
        },
        DataLabels = new DataLabels
        {
            Enabled = true
        },
        Responsive =
        [
            new()
            {
                Breakpoint = 768,
                Options = new ApexChartOptions<QueueData>
                {
                    Chart = new Chart
                    {
                        Height = 300
                    },
                    Legend = new Legend
                    {
                        Position = LegendPosition.Bottom
                    }
                }
            }
        ],
        Theme = new Theme()
        {
            Mode = IsDarkMode ? Mode.Dark : Mode.Light
        }
    };

    [CascadingParameter] public UserProfile UserProfile { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _loading = true;
        
        var result = await GetNewMediator().Send(
            new GetServiceDeskQueueSummary.Query
            {
                CurrentUser = UserProfile
            },
            ComponentCancellationToken);

        if (result is { Succeeded: true, Data: not null })
        {
            _enrolmentPqa = result.Data.EnrolmentPqaCount;
            _enrolmentQa1 = result.Data.EnrolmentQa1Count + result.Data.EnrolmentQa1InProgress;
            _enrolmentQa2 = result.Data.EnrolmentQa2Count + result.Data.EnrolmentQa2InProgress;
            _enrolmentEscalation = result.Data.EnrolmentEscalationCount + result.Data.EnrolmentEscalationInProgress;
            _activityPqa = result.Data.ActivityPqaCount;
            _activityQa1 = result.Data.ActivityQa1Count + result.Data.ActivityQa1InProgress;
            _activityQa2 = result.Data.ActivityQa2Count + result.Data.ActivityQa2InProgress;
            _activityEscalation = result.Data.ActivityEscalationCount + result.Data.ActivityEscalationInProgress;
        }

        PrepareChartData();

        _loading = false;
    }

    private void PrepareChartData()
    {
        _enrolmentData =
        [
            new QueueData
            {
                Stage = "PQA",
                Count = _enrolmentPqa
            },
            new QueueData
            {
                Stage = "QA1",
                Count = _enrolmentQa1
            },
            new QueueData
            {
                Stage = "QA2",
                Count = _enrolmentQa2
            },
            new QueueData
            {
                Stage = "Escalation",
                Count = _enrolmentEscalation
            }
        ];

        _activityData =
        [
            new QueueData
            {
                Stage = "PQA",
                Count = _activityPqa
            },
            new QueueData
            {
                Stage = "QA1",
                Count = _activityQa1
            },
            new QueueData
            {
                Stage = "QA2",
                Count = _activityQa2
            },
            new QueueData
            {
                Stage = "Escalation",
                Count = _activityEscalation
            }
        ];
    }

    public class QueueData
    {
        public string Stage { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
