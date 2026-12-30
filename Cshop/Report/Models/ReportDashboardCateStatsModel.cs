using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportDashboardCateStatsModel
    {
        [Display(Name = "Total")]
        public int? Total { get; set; }

        [Display(Name = "Visible on web")]
        public int? ActiveWebCount { get; set; }

        [Display(Name = "Visible on pos")]
        public int? ActivePosCount { get; set; }

        [Display(Name = "Invisible on web")]
        public int? InactiveWebCount { get; set; }

        [Display(Name = "Invisible on pos")]
        public int? InactivePosCount { get; set; }


    }
}