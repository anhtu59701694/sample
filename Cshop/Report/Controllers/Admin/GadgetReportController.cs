using Claw.Core;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using System;
using System.Web.Mvc;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    public class GadgetReportController : BaseController, IDB
    {


        #region GadgetReportController

        public GadgetReportController(IDataService ds)
            : base(ds)
        {
        }

        #endregion

        #region Custormer
        [HttpGet]
        public ActionResult Customers()
        {
            var customer = ReportMgr.ReportCustomerDashboard(this);
            ViewBag.Customer = customer;

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Customers.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Customers.cshtml");
        }
        #endregion
               
        #region Products
        [HttpGet]
        public ActionResult Products()
        {
            var cateProd = ReportMgr.ReportProductDashboard(this);
            ViewBag.Product = cateProd.Item2;

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Products.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Products.cshtml");
        }
        #endregion

        #region Categories
        [HttpGet]
        public ActionResult Categories()
        {
            var cateProd = ReportMgr.ReportProductDashboard(this);
            ViewBag.Category = cateProd.Item1;

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Categories.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Categories.cshtml");
        }
        #endregion

        #region Month statistics
        [HttpGet]
        public ActionResult Monthstatistic()
        {
            var fromYear = DateTime.Now.AddYears(-1).Year;
            var toYear = DateTime.Now.Year;
            ViewBag.MonthlyReport = ReportMgr.ReportSales(this, fromYear, 1, toYear, 12);

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Monthstatistic.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Monthstatistic.cshtml");
        }
        #endregion

        #region Daily statistics
        [HttpGet]
        public ActionResult Dailystatistic()
        {
            var now = DateTime.Now;
            var prevMonth = now.AddMonths(-1);
            ViewBag.Chart = ReportMgr.ReportOrderDashboardChart(this, new DateTime(prevMonth.Year, prevMonth.Month, 1), now.AddMinutes(1));

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Dailystatistic.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Dailystatistic.cshtml");
        }
        #endregion

        #region Order
        [HttpGet]
        public ActionResult Orders()
        {
            ViewBag.RecentOrders = ReportMgr.GetOrderRecents(this, null, 1, 10);

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Orders.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Orders.cshtml");
        }
        #endregion

        #region Product sale statistic
        [HttpGet]
        public ActionResult ProductSaleStatistic()
        {
            ViewBag.State = ReportMgr.ReportOrderDashboardStat(this);

            var viewPath = string.Format("~/Claw/Sites/{0}/Modules/EShop/Gadget/Productsalestatistic.cshtml", CurrentSite.SiteFolder);
            var path = Globals.MapPath(viewPath);

            if (System.IO.File.Exists(path))
                return View(viewPath);

            return PartialView("~/Claw/Sites/Default/Modules/EShop/Gadget/Productsalestatistic.cshtml");
        }
        #endregion

       

    }
}