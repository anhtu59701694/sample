using System.ComponentModel.DataAnnotations;

namespace Claw.Modules.Eshop.Models
{
    public class ReportDashboardOrderStatsModel
    {
        [Display(Name = "This year sales")]
        public OMoney YearTotalSales { get; set; }
        public OMoney YearTotalSalesWoo { get; set; }
        public OMoney YearTotalSalesShip { get; set; }
        public OMoney YearTotalSalesPay { get; set; }
        public OMoney YearTotalSalesVat => YearTotalSales - YearTotalSalesWoo - YearTotalSalesShip - YearTotalSalesPay;

        public OMoney YearTotalSalesCpos { get; set; }

        public OMoney YearTotalSalesGift { get; set; }

        public OMoney YearTotalSalesGiftN { get; set; }

        [Display(Name = "This year sales count")]
        public int? YearTotalCount { get; set; }

        public int? YearTotalCountCpos { get; set; }

        public int? YearTotalCountGift { get; set; }

        public int? YearTotalCountGiftN { get; set; }

        [Display(Name = "This month sales")]
        public OMoney MonthTotalSales { get; set; }
        public OMoney MonthTotalSalesWoo { get; set; }
        public OMoney MonthTotalSalesShip { get; set; }
        public OMoney MonthTotalSalesPay { get; set; }
        public OMoney MonthTotalSalesVat => MonthTotalSales - MonthTotalSalesWoo - MonthTotalSalesShip - MonthTotalSalesPay;

        public OMoney MonthTotalSalesCpos { get; set; }

        public OMoney MonthTotalSalesGift { get; set; }

        public OMoney MonthTotalSalesGiftN { get; set; }

        [Display(Name = "This month sales count")]
        public int? MonthTotalCount { get; set; }

        public int? MonthTotalCountCpos { get; set; }

        public int? MonthTotalCountGift { get; set; }

        public int? MonthTotalCountGiftN { get; set; }

        [Display(Name = "This week sales")]
        public OMoney WeekTotalSales { get; set; }
        public OMoney WeekTotalSalesWoo { get; set; }
        public OMoney WeekTotalSalesShip { get; set; }
        public OMoney WeekTotalSalesPay { get; set; }
        public OMoney WeekTotalSalesVat => WeekTotalSales - WeekTotalSalesWoo - WeekTotalSalesShip - WeekTotalSalesPay;

        public OMoney WeekTotalSalesCpos { get; set; }

        public OMoney WeekTotalSalesGift { get; set; }

        public OMoney WeekTotalSalesGiftN { get; set; }

        [Display(Name = "This week sales count")]
        public int? WeekTotalCount { get; set; }

        public int? WeekTotalCountCpos { get; set; }

        public int? WeekTotalCountGift { get; set; }

        public int? WeekTotalCountGiftN { get; set; }

        [Display(Name = "Today sales")]
        public OMoney DayTotalSales { get; set; }
        public OMoney DayTotalSalesWoo { get; set; }
        public OMoney DayTotalSalesShip { get; set; }
        public OMoney DayTotalSalesPay { get; set; }
        public OMoney DayTotalSalesVat => DayTotalSales - DayTotalSalesWoo - DayTotalSalesShip - DayTotalSalesPay;

        public OMoney DayTotalSalesCpos { get; set; }

        public OMoney DayTotalSalesGift { get; set; }

        public OMoney DayTotalSalesGiftN { get; set; }

        [Display(Name = "Today sales count")]
        public int? DayTotalCount { get; set; }

        public int? DayTotalCountCpos { get; set; }

        public int? DayTotalCountGift { get; set; }

        public int? DayTotalCountGiftN { get; set; }
    }
}