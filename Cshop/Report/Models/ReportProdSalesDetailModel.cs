using Claw.Modules.Eshop;
using System;
using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportProdSalesDetailModel
    {
        private ODateTime _date;

        public int Id { get { return Year * 10000 + Month * 100 + Day; } }

        [Display(Name = "Year")]
        public int Year { get; set; }

        [Display(Name = "Month")]
        public int Month { get; set; }

        [Display(Name = "Day")]
        public int Day { get; set; }

        #region Date

        [Display(Name = "Date")]
        public ODateTime Date
        {
            get
            {
                if (_date == null) _date = new ODateTime(new DateTime(Year, Month, Day));
                return _date;
            }
        }
 
        #endregion

        [Display(Name = "Unit sold")]
        public int Quantity { get; set; }

        [Display(Name = "Total cost")]
        public OMoney TotalCost { get; set; }

        [Display(Name = "Total sales")]
        public OMoney TotalSales { get; set; }

        [Display(Name = "Total discount")]
        public OMoney TotalDiscount { get; set; }

        [Display(Name = "Gross profit")]
        public OMoney Profit
        {
            get { return TotalCost == null ? null : TotalSales.Value - TotalCost.Value; }
        }
    }
}