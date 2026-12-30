using System;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportPaymentModel
    {
        private string _monthYear;

        public int Id { get { return Year * 100 + Month; } }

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
                if (_monthYear == null)
                    _monthYear = Id == 0 ? "" : new ODateTime(new DateTime(Year, Month, 1)).GetMonthYearText();
                return _monthYear;
            }
        }

        #endregion

        [Display(Name = "Betalingsmåte")]
        public string PaymentMethodName { get; set; }

        [Display(Name = "Totalt (eks. mva)")]
        public OMoneyMc TotalSalesExclVat { get; set; }

        [Display(Name = "Merverdiavgift")]
        public OMoneyMc TotalVat { get; set; }

        [Display(Name = "Totalt (inkl. mva)")]
        public OMoneyMc TotalSalesInclVat { get; set; }

        public string Currency { get; set; }

        public int Orders { get; set; }
    }
}