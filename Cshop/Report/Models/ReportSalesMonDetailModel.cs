using Claw.Modules.Eshop;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportSalesMonDetailModel
    {
        public int Id { get { return Year*10000 + Month*100 + Day; } }

        [Display(Name = "Year")]
        public int Year { get; set; }

        [Display(Name = "Month")]
        public int Month { get; set; }

        [Display(Name = "Day")]
        public int Day { get; set; }

        [Display(Name = "Canceled sales")]
        public int CanceledCount { get; set; }

        [Display(Name = "Sent count")]
        public int SentCount { get; set; }

        [Display(Name = "Incompleted count")]
        public int IncompletedCount { get; set; }

        [Display(Name = "Credit count")]
        public int CreditCount { get; set; }

        [Display(Name = "Total sales")]
        public OMoney TotalSales { get; set; }

        public string DayExport { get;set; }


        [Display(Name = "Non-recurring count")]
        public int OrdersNonRecur { get; set; }
        public int OrdersRecurring { get; set; }

        [Display(Name = "New recurring count")]
        public int OrdersRecurNew { get; set; }

        [Display(Name = "Old recurring count")]
        public int OrdersRecurOld { get { return OrdersRecurring - OrdersRecurNew; } }

        public int OrdersCount { get { return OrdersNonRecur + OrdersRecurring; } }


        [Display(Name = "Non-recurring total")]
        public OMoney TotalSalesNonRecur { get; set; }
        public OMoney TotalSalesRecurring { get; set; }

        [Display(Name = "New recurring total")]
        public OMoney TotalSalesRecurNew { get; set; }

        [Display(Name = "Old recurring total")]
        public OMoney TotalSalesRecurOld { get { return TotalSalesRecurring - TotalSalesRecurNew; } }
    }
}