using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportDashboardProdStatsModel
    {
        #region StatusModel
        public class StatusModel
        {
            public int Id { get; set; }

            public string Name { get; set; }

            [Display(Name = "Visible")]
            public int? ActiveCount { get; set; }

            [Display(Name = "Invisible")]
            public int? InactiveCount { get; set; }

            //
            [Display(Name = "Visible bundle")]
            public int? ActiveBundleCount { get; set; }

            [Display(Name = "Invisible bundle")]
            public int? InactiveBundleCount { get; set; }
        }
        #endregion

        [Display(Name = "Total")]
        public int? Total { get; set; }

        [Display(Name = "Visible on pos")]
        public int? ActivePos { get; set; }

        [Display(Name = "Invisible on pos")]
        public int? InactivePos { get; set; }

        [Display(Name = "Visible on web")]
        public int? ActiveWeb { get; set; }

        [Display(Name = "Invisible on web")]
        public int? InactiveWeb { get; set; }

        //new
        [Display(Name = "Total bundle")]
        public int? TotalBundle { get; set; }

        [Display(Name = "Visible bundle on pos")]
        public int? ActiveBundlePos { get; set; }

        [Display(Name = "Invisible bundle on pos")]
        public int? InactiveBundlePos { get; set; }

        [Display(Name = "Visible bundle on web")]
        public int? ActiveBundleWeb { get; set; }

        [Display(Name = "Invisible bundle on web")]
        public int? InactiveBundleWeb { get; set; }

        public List<StatusModel> Statuses { get; set; }
    }
}