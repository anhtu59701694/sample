using Claw.Modules.Eshop;
using System;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportSalesMonModel
    {
        private string _monthYear;

        public int Id { get { return Year*100 + Month; } }

        [Display(Name = "Year")]
        public int Year { get; set; }

        [Display(Name = "Month")]
        public int Month { get; set; }

        #region MonthYear

        [Display(Name = "Month")]
        public string MonthYear
        {
            get
            {
                if (_monthYear == null) _monthYear = new ODateTime(new DateTime(Year, Month, 1)).GetMonthYearText();
                return _monthYear;
            }
        } 

        #endregion

        [Display(Name = "Canceled count")]
        public int CanceledCount { get; set; }

        [Display(Name = "Sent count")]
        public int SentCount { get; set; }

        [Display(Name = "Incompleted count")]
        public int IncompletedCount { get; set; }

        [Display(Name = "Credit count")]
        public int CreditCount { get; set; }

        [Display(Name = "Total sales")]
        public OMoney TotalSales { get; set; }


        [Display(Name = "Non-recurring count")]
        public int OrdersNonRecur { get; set; }
        public int OrdersRecurring { get; set; }

        [Display(Name = "New recurring count")]
        public int OrdersRecurNew { get; set; }

        [Display(Name = "Old recurring count")]
        public int OrdersRecurOld { get { return OrdersRecurring - OrdersRecurNew; } }


        [Display(Name = "Order count")] 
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