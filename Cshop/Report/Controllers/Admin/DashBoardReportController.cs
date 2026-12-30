using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    public class DashBoardReportController : BaseController, IDB
    {
        private const string IndexView = "Admin/DashBoardReport.cshtml";

        #region DashBoardReportController
        public DashBoardReportController(IDataService ds)
            : base(ds)
        {
        } 
        #endregion

        #region Index
        public ActionResult Index()
        {
            var cateProd = ReportMgr.ReportProductDashboard(this);

            ViewBag.Category = cateProd.Item1;
            ViewBag.Product = cateProd.Item2;
            ViewBag.Customer = ReportMgr.ReportCustomerDashboard(this);
            ViewBag.State = ReportMgr.ReportOrderDashboardStat(this);
            ViewBag.RecentOrders = ReportMgr.GetOrderRecents(this, null, 1, 10);

            var now = DateTime.Now;
            var prevMonth = now.AddMonths(-1);
            List<dynamic> lst0, lst1, lst2;
            ViewBag.Chart = lst0 = ReportMgr.ReportOrderDashboardChart(this, new DateTime(prevMonth.Year, prevMonth.Month, 1), now.AddMinutes(1), orderType: OrderType.Web);
            ViewBag.ChartCpos = lst1 = ReportMgr.ReportOrderDashboardChart(this, new DateTime(prevMonth.Year, prevMonth.Month, 1), now.AddMinutes(1), orderType: OrderType.Pos);
            ViewBag.ChartTotal = lst2 = ReportMgr.ReportOrderDashboardChart(this, new DateTime(prevMonth.Year, prevMonth.Month, 1), now.AddMinutes(1));

            DateTime prevMonth2 = now.Date.AddMonths(-12), prevMonth2x = new DateTime(prevMonth2.Year, prevMonth2.Month, 1);
            ViewBag.Chart2 = ReportMgr.ReportOrderDashboardChart(this, prevMonth2x, prevMonth2x.AddMonths(1).AddDays(-1).Date, orderType: OrderType.Web).Concat(lst0.Where(m => m.Month == now.Month)).ToList();
            ViewBag.Chart2Cpos = ReportMgr.ReportOrderDashboardChart(this, prevMonth2x, prevMonth2x.AddMonths(1).AddDays(-1).Date, orderType: OrderType.Pos).Concat(lst0.Where(m => m.Month == now.Month)).ToList();
            ViewBag.Chart2Total = ReportMgr.ReportOrderDashboardChart(this, prevMonth2x, prevMonth2x.AddMonths(1).AddDays(-1).Date).Concat(lst0.Where(m => m.Month == now.Month)).ToList();

            var fromYear = DateTime.Now.AddYears(-1).Year;
            var toYear = DateTime.Now.Year;
            ViewBag.MonthlyReport = ReportMgr.ReportSales(this, fromYear, 1, toYear, 12, (byte)OrderType.Web);
            ViewBag.MonthlyReportCpos = ReportMgr.ReportSales(this, fromYear, 1, toYear, 12, (byte)OrderType.Pos);
            ViewBag.MonthlyReportTotal = ReportMgr.ReportSales(this, fromYear, 1, toYear, 12);

            return ClawView(IndexView);
        } 
        #endregion

        #region Orders
        public ActionResult Orders(byte? id, int? type, bool? backorder, bool? cart)
        {
            int totalRows;
            var orderStatusId = id;

            var orders = cart == true
                ? CartMgr.GetAll(this, 1, 10, out totalRows)
                : (backorder != null || type != null
                    ? OrderMgr.GetAll(this, null, null, 1, 10, out totalRows, backorder: backorder, type: type)
                    : ReportMgr.GetOrderRecents(this, orderStatusId, 1, 10)
                    );

            orders.Action(m =>
            {
                var raw = m.GetRaw();

                if (raw.GiftCardTotal != 0)
                    m.FinalTotal = m.FinalTotal.Value + raw.GiftCardTotal;  
            });

            return Json(new { error = 0, status = orderStatusId, data = orders }, JsonRequestBehavior.AllowGet);
        }
        #endregion

        #region Summary
        public ActionResult Summary(int? type, string orderStatuses)
        {
            var hSql = string.Format(@"select ord.OrderStatus, count(*), sum(FinalTotal)
            from {0} ord where 1 = 1 ", typeof(Domain.Order));

            if (type != null) hSql += " and ord.Type = " + type;

            if (!orderStatuses.IsNullOrEmpty())
                hSql += string.Format(" and ord.OrderStatus in ({0}) ", orderStatuses.Split(',', ';').Where(m => m.TryParseInt() >= 0).ToString(", "));

            hSql += @" group by ord.OrderStatus ";

            var ret = BaseMgr.GetList<object[]>(this, hSql).Select(m => new {
                OrderStatus = m[0].SafeChangeType<byte>(),
                Count = m[1].SafeChangeType<int>(), 
                Total = m[2].SafeChangeType<decimal>() 
            });

            return JsonStatus("Summary", true, null, x => x.Data = new { Count = ret.Sum(m => m.Count), Total = ret.Sum(m => m.Total).ToOMoneyMc(true, true).SafeProp(z => new { z.Value, z.Text }), Statuses = ret.ToDictionary(m => m.OrderStatus, m => new { m.Count, Total = m.Total.ToOMoneyMc(true, true).SafeProp(z => new { z.Value, z.Text }) }) });
        }
        #endregion

        #region ListCategory

        [ValidateInput(false)]
        public ActionResult ListCategory(bool? visibilityweb, bool? visibilitypos, string mode, string lang)
        {
            return RedirectToAction("Index", "Category", new { visibilityweb, visibilitypos, mode, lang });
        }

        #endregion

        #region ListProduct

        [ValidateInput(false)]
        public ActionResult ListProduct(bool? visibilityweb, bool? visibilitypos, int? status, string mode, string lang)
        {
            return RedirectToAction("Index", "Product", new { visibilityweb, visibilitypos, status, mode, lang });
        }
        [ValidateInput(false)]
        public ActionResult ListBundleProduct(bool? visibilityweb, bool? visibilitypos, int? status, string mode, string lang)
        {
            return RedirectToAction("Index", "BundleProduct", new { visibilityweb, visibilitypos, status, mode, lang });
        }
        #endregion

        #region ListCustomer

        [ValidateInput(false)]
        public ActionResult ListCustomer(int? groupid, string mode, string lang)
        {
            return RedirectToAction("Index", "Customer", new { groupid, mode, lang });
        }

        #endregion

    }
}