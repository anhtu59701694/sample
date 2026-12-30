using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public partial class ZReportDetailModel
    {
        public int Id { get; set; }

        public int? ReportId { get; set; }

        public int? CategoryId { get; set; }

        [Display(Name = "Total sum eks. mva")]
        public OMoney TotalExc { get; set; }

        [Display(Name = "Total sum mva")]
        public OMoney TotalVAT { get; set; }

        [Display(Name = "Total sum inkl. mva")]
        public OMoney TotalInc { get; set; }

        public string CategoryName { get; set; }
    }
}