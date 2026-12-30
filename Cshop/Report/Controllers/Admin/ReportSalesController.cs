using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Mvc;
using System.Linq;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportSalesController : BaseController
    {
        public ReportSalesController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ODateTime fromdate, ODateTime todate)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.FromDate = fromdate;
            ViewBag.ToDate = todate;

            return ClawView("Admin/ReportSalesIndex.cshtml");
        }

        #endregion

        #region Detail

        [ValidateInput(false)]
        public ActionResult Detail(int id, string mode, string lang)
        {
            var year = id / 100;
            var month = id % 100;

            if (year < 2000 || year > 2100 || month < 1 || month > 12)
                return RedirectToAction("Index", new { mode, lang });

            ViewBag.Settings = GetSettings();
            ViewBag.FromDate = new ODateTime(new DateTime(year, month, 1));
            ViewBag.ToDate = new ODateTime(new DateTime(year, month, 1).AddMonths(1).AddDays(-1));


            return ClawView("Admin/ReportSalesDetail.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            string sortField = "Id";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(sortField, sortDir);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        private List<ReportSalesMonModel> ListRaw(string sortField = "Id", SortDirection sortDir = SortDirection.Descending)
        {
            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false) ?? DateTime.Now;
            var incNewOrder = QParam.GetField<bool>("incneworder", false);
            var incPrevYear = QParam.GetField<bool>("incprevyear", false);

            var fromdatePrev = fromdate.IsNull() ? null : new ODateTime(fromdate.Value.Value.AddYears(-1));
            var todatePrev = todate.IsNull() ? new ODateTime(DateTime.Now.AddYears(-1)) : new ODateTime(todate.Value.Value.AddYears(-1));

            var items = (sortField.InList("Id") && incPrevYear && !fromdate.IsNull() && todate.Value.Value.Year == fromdate.Value.Value.Year
                ? ReportMgr.ReportSales(this, fromdatePrev, todatePrev, null, incNewOrder)
                    .Concat(ReportMgr.ReportSales(this, fromdate, todate, null, incNewOrder))
                    .OrderBy(m => m.Month).ThenBy(m => m.Year).ToList()
                : ReportMgr.ReportSales(this, fromdate, todate, null, incNewOrder))
                .Select(x => new ReportSalesMonModel()
                {
                    Year = ((object) x.Year).SafeChangeType<int>(),
                    Month = ((object)x.Month).SafeChangeType<int>(),
                    SentCount = ((object)x.SentCount).SafeChangeType<int>(),
                    CanceledCount = ((object)x.CanceledCount).SafeChangeType<int>(),
                    CreditCount = ((object)x.CreditCount).SafeChangeType<int>(),
                    IncompletedCount = ((object)x.IncompletedCount).SafeChangeType<int>(),
                    TotalSales = ((object)x.TotalSales).SafeChangeType<decimal?>().ToOMoney(true),
                    OrdersNonRecur = ((object)x.OrdersNonRecur).SafeChangeType<int>(),
                    OrdersRecurNew = ((object)x.OrdersRecurNew).SafeChangeType<int>(),
                    OrdersRecurring = ((object)x.OrdersRecurring).SafeChangeType<int>(),
                    TotalSalesNonRecur = ((object)x.TotalSalesNonRecur).SafeChangeType<int>(),
                    TotalSalesRecurNew = ((object)x.TotalSalesRecurNew).SafeChangeType<int>(),
                    TotalSalesRecurring = ((object)x.TotalSalesRecurring).SafeChangeType<int>()
                }).ToList();

            var asc = sortDir == SortDirection.Ascending;

            #region Sorting

            switch (sortField)
            {
                case "MonthYear":
                    items = (asc ? items.OrderBy(x => x.MonthYear) : items.OrderByDescending(x => x.MonthYear)).ToList();
                    break;
                case "CanceledCount":
                    items = (asc ? items.OrderBy(x => x.CanceledCount) : items.OrderByDescending(x => x.CanceledCount)).ToList();
                    break;
                case "SentCount":
                    items = (asc ? items.OrderBy(x => x.SentCount) : items.OrderByDescending(x => x.SentCount)).ToList();
                    break;
                case "CreditCount":
                    items = (asc ? items.OrderBy(x => x.CreditCount) : items.OrderByDescending(x => x.CreditCount)).ToList();
                    break;
                case "IncompletedCount":
                    items = (asc ? items.OrderBy(x => x.IncompletedCount) : items.OrderByDescending(x => x.IncompletedCount)).ToList();
                    break;
                case "TotalSales":
                    items = (asc ? items.OrderBy(x => x.TotalSales) : items.OrderByDescending(x => x.TotalSales)).ToList();
                    break;
                case "OrdersNonRecur":
                    items = (asc ? items.OrderBy(x => x.OrdersNonRecur) : items.OrderByDescending(x => x.OrdersNonRecur)).ToList();
                    break;
                case "OrdersRecurNew":
                    items = (asc ? items.OrderBy(x => x.OrdersRecurNew) : items.OrderByDescending(x => x.OrdersRecurNew)).ToList();
                    break;
                case "OrdersRecurOld":
                    items = (asc ? items.OrderBy(x => x.OrdersRecurOld) : items.OrderByDescending(x => x.OrdersRecurOld)).ToList();
                    break;
                case "TotalSalesNonRecur":
                    items = (asc ? items.OrderBy(x => x.TotalSalesNonRecur) : items.OrderByDescending(x => x.TotalSalesNonRecur)).ToList();
                    break;
                case "TotalSalesRecurNew":
                    items = (asc ? items.OrderBy(x => x.TotalSalesRecurNew) : items.OrderByDescending(x => x.TotalSalesRecurNew)).ToList();
                    break;
                case "TotalSalesRecurOld":
                    items = (asc ? items.OrderBy(x => x.TotalSalesRecurOld) : items.OrderByDescending(x => x.TotalSalesRecurOld)).ToList();
                    break;
            }

            #endregion

            return items;
        }

        #endregion

        #region ListDetail

        [ValidateInput(false)]
        public ActionResult ListDetail([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            string sortField = "Id";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListDetailRaw(sortField, sortDir);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        private List<ReportSalesMonDetailModel> ListDetailRaw(string sortField = "Id", SortDirection sortDir = SortDirection.Descending)
        {
            var id = GetParam<int>("id");
            var year = id/100;
            var month = id%100;
            var incNewOrder = QParam.GetField<bool>("incneworder", false);
            var incPrevYear = QParam.GetField<bool>("incprevyear", false);

            if (year < 2000 || year > 2100 || month < 1 || month > 12)
                return new List<ReportSalesMonDetailModel>();

            var prevDate = new DateTime(year, month, 1).AddYears(-1);

            var items = (sortField.InList("Id") && incPrevYear
                ? ReportMgr.ReportSalesDetail(this, prevDate.Year, prevDate.Month, incNewOrder)
                    .Concat(ReportMgr.ReportSalesDetail(this, year, month, incNewOrder))
                    .OrderBy(m => m.Day).ThenBy(m => m.Year).ToList()
                : ReportMgr.ReportSalesDetail(this, year, month, incNewOrder))
                .Select(x => new ReportSalesMonDetailModel()
                {
                    Year = ((object) x.Year).SafeChangeType<int>(),
                    Month = ((object)x.Month).SafeChangeType<int>(),
                    Day = ((object)x.Day).SafeChangeType<int>(),
                    SentCount = ((object)x.SentCount).SafeChangeType<int>(),
                    CreditCount = ((object)x.CreditCount).SafeChangeType<int>(),
                    CanceledCount = ((object)x.CanceledCount).SafeChangeType<int>(),
                    IncompletedCount = ((object)x.IncompletedCount).SafeChangeType<int>(),
                    TotalSales = ((object)x.TotalSales).SafeChangeType<decimal?>().ToOMoney(true),
                    OrdersNonRecur = ((object)x.OrdersNonRecur).SafeChangeType<int>(),
                    OrdersRecurNew = ((object)x.OrdersRecurNew).SafeChangeType<int>(),
                    OrdersRecurring = ((object)x.OrdersRecurring).SafeChangeType<int>(),
                    TotalSalesNonRecur = ((object)x.TotalSalesNonRecur).SafeChangeType<int>(),
                    TotalSalesRecurNew = ((object)x.TotalSalesRecurNew).SafeChangeType<int>(),
                    TotalSalesRecurring = ((object)x.TotalSalesRecurring).SafeChangeType<int>()
                }).ToList();

            var asc = sortDir == SortDirection.Ascending;

            #region Sorting

            switch (sortField)
            {
                case "Day":
                    items = (asc ? items.OrderBy(x => x.Day) : items.OrderByDescending(x => x.Day)).ToList();
                    break;
                case "CanceledCount":
                    items = (asc ? items.OrderBy(x => x.CanceledCount) : items.OrderByDescending(x => x.CanceledCount)).ToList();
                    break;
                case "SentCount":
                    items = (asc ? items.OrderBy(x => x.SentCount) : items.OrderByDescending(x => x.SentCount)).ToList();
                    break;
                case "CreditCount":
                    items = (asc ? items.OrderBy(x => x.CreditCount) : items.OrderByDescending(x => x.CreditCount)).ToList();
                    break;
                case "IncompletedCount":
                    items = (asc ? items.OrderBy(x => x.IncompletedCount) : items.OrderByDescending(x => x.IncompletedCount)).ToList();
                    break;
                case "TotalSales":
                    items = (asc ? items.OrderBy(x => x.TotalSales) : items.OrderByDescending(x => x.TotalSales)).ToList();
                    break;
                case "OrdersNonRecur":
                    items = (asc ? items.OrderBy(x => x.OrdersNonRecur) : items.OrderByDescending(x => x.OrdersNonRecur)).ToList();
                    break;
                case "OrdersRecurNew":
                    items = (asc ? items.OrderBy(x => x.OrdersRecurNew) : items.OrderByDescending(x => x.OrdersRecurNew)).ToList();
                    break;
                case "OrdersRecurOld":
                    items = (asc ? items.OrderBy(x => x.OrdersRecurOld) : items.OrderByDescending(x => x.OrdersRecurOld)).ToList();
                    break;
                case "TotalSalesNonRecur":
                    items = (asc ? items.OrderBy(x => x.TotalSalesNonRecur) : items.OrderByDescending(x => x.TotalSalesNonRecur)).ToList();
                    break;
                case "TotalSalesRecurNew":
                    items = (asc ? items.OrderBy(x => x.TotalSalesRecurNew) : items.OrderByDescending(x => x.TotalSalesRecurNew)).ToList();
                    break;
                case "TotalSalesRecurOld":
                    items = (asc ? items.OrderBy(x => x.TotalSalesRecurOld) : items.OrderByDescending(x => x.TotalSalesRecurOld)).ToList();
                    break;
            }

            #endregion

            return items;
        }

        #endregion

        #region GetChartData
        [ValidateInput(false)]
        public ActionResult GetChartData(string type)
        {
            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false) ?? DateTime.Now;
            var incPrevYear = QParam.GetField<bool>("incprevyear", false);
            var incPrev = incPrevYear && !fromdate.IsNull() && todate.Value.Value.Year == fromdate.Value.Value.Year;

            var lst2 = ListRaw();
            var format = null as string;

            var tmp = new Dictionary<string, string>
               {
                    {"total", "reportsales_total".ModLocalize("Total sales") },
                    {"totalold", "reportsales_totalold".ModLocalize("Old recurring total") },
                    {"totalnew", "reportsales_totalnew".ModLocalize("New recurring total") },
                    {"totalcurnone", "reportsales_totalcurnone".ModLocalize("Non-recurring total") },
                    {"countrecurnone", "reportsales_countrecurnone".ModLocalize("Non-recurring count") },
                    {"countrecurnew", "reportsales_countrecurnew".ModLocalize("New recurring count") },
                    {"countrecurold", "reportsales_countrecurold".ModLocalize("Old recurring count") },
                    {"count", "reportsales_count".ModLocalize("Order count") }
               };

            #region fSel
            Func<ReportSalesMonModel, string, decimal> fSel = (m, type2) =>
            {
                switch (type2)
                {
                    case "countrecurold":
                        format = format ?? "n0";
                        return m.OrdersRecurOld;
                    case "countrecurnew":
                        format = format ?? "n0";
                        return m.OrdersRecurNew;
                    case "countrecurnone":
                        format = format ?? "n0";
                        return m.OrdersNonRecur;
                    case "count":
                        format = format ?? "n0";
                        return m.OrdersCount;
                    case "totalold":
                        format = format ?? "n2";
                        return m.TotalSalesRecurOld.Value ?? 0;
                    case "totalnew":
                        format = format ?? "n2";
                        return m.TotalSalesRecurNew.Value ?? 0;
                    case "totalcurnone":
                        format = format ?? "n2";
                        return m.TotalSalesNonRecur.Value ?? 0;
                    case "total":
                        format = format ?? "n2";
                        return m.TotalSales.Value ?? 0;
                    default:
                        return 0;
                }
            };
            #endregion

            var dFrom = fromdate.IsNull() ? DateTime.MinValue : fromdate.Value.Value;
            var dTo = todate.IsNull() ? DateTime.MinValue : todate.Value.Value;
            var seq = new List<int>();
            var seqPrev = new List<int>();
            int minVal = dFrom.Year * 100 + dFrom.Month, maxVal = dTo.Year * 100 + dTo.Month;

            #region Seq
            if (!fromdate.IsNull())
            {
                Enumerable.Range(dFrom.Year, dTo.Year - dFrom.Year + 1).Action(m =>
                {
                    Enumerable.Range(1, 12).Where(x => m * 100 + x >= minVal && m * 100 + x <= maxVal).Action(x =>
                    {
                        seq.Add(m * 100 + x);
                        if (incPrev) seqPrev.Add((m - 1) * 100 + x);
                    });
                });
                if (dFrom.Year < dTo.Year)
                {
                    if (dFrom.Month > 1) Enumerable.Range(1, dFrom.Month - 1).Action(m => seq.Add(dFrom.Year * 100 + m));
                    if (dTo.Month < 12) Enumerable.Range(dTo.Month, 12 - dTo.Month).Action(m => seq.Add(dTo.Year * 100 + m));
                }
            }
            #endregion

            Func<string ,List<ReportSalesMonModel>, bool, Tuple<List<object>, List<string>>> fData = (type2, items, cate) =>
            {
                var chartData2 = items.Select(x => new { x.Year, x.Month, Total = fSel(x, type2) }).Concat(seq.Concat(seqPrev).Select(m => new { Year = m / 100, Month = m % 100, Total = 0m }))
                    .GroupBy(x => x.Year, (key, lst) => new { Year = key, Items = lst.GroupBy(z => z.Month).Select(z => z.OrderByDescending(w => w.Total).FirstOrDefault()).ToList() })
                    .OrderBy(m => m.Year).ToList();
                var chartCategory2 = chartData2.SelectMany(x => x.Items.Select(w => w.Month)).Distinct().OrderBy(x => x).ToList();

                var chartData2x = chartData2.Select(x => new { stack = string.Format("{0}", x.Year), name = string.Format("{1} {0}", x.Year, ("reportsales_" + type2).ModLocalize()), data = x.Items.OrderBy(z => z.Month).Select(w => w.Total) });
                var chartCategory2x = cate ? chartCategory2.Select(x => string.Format("{0:00}", x)).ToList() : null;

                return new Tuple<List<object>, List<string>>(chartData2x.Cast<object>().ToList(), chartCategory2x);
            };

            var chartData = new List<object>();
            var chartCategory = new List<string>();

            if (type.InList("total"))
            {
                var tmp0 = fData(type, lst2, true);
                chartData = tmp0.Item1;
                chartCategory = tmp0.Item2;
                var tmp1 = fData("totalold", lst2, false);
                var tmp2 = fData("totalnew", lst2, false);
                var tmp3 = fData("totalcurnone", lst2, false);

                chartData.AddRange(tmp1.Item1);
                chartData.AddRange(tmp2.Item1);
                chartData.AddRange(tmp3.Item1);
            }
            else
            {
                var tmp0 = fData(type, lst2, true);
                chartData = tmp0.Item1;
                chartCategory = tmp0.Item2;
                var tmp1 = fData("countrecurnone", lst2, false);
                var tmp2 = fData("countrecurnew", lst2, false);
                var tmp3 = fData("countrecurold", lst2, false);

                chartData.AddRange(tmp1.Item1);
                chartData.AddRange(tmp2.Item1);
                chartData.AddRange(tmp3.Item1);
            }

            return JsonStatus("", true, null, x => x.Data = new { chartData, chartCategory, format });
        }

        #endregion

        #region GetChartDataDetail
        [ValidateInput(false)]
        public ActionResult GetChartDataDetail(string type)
        {
            var id = GetParam<int>("id");
            var year = id / 100;
            var month = id % 100;
            var incPrevYear = QParam.GetField<bool>("incprevyear", false);

            var items = ListDetailRaw();
            var format = null as string;

            #region fSel
            Func<ReportSalesMonDetailModel, decimal> fSel = (m) =>
            {
                switch (type)
                {
                    case "countrecurold":
                        format = format ?? "n0";
                        return m.OrdersRecurOld;
                    case "countrecurnew":
                        format = format ?? "n0";
                        return m.OrdersRecurNew;
                    case "countrecurnone":
                        format = format ?? "n0";
                        return m.OrdersNonRecur;
                    case "count":
                        format = format ?? "n0";
                        return m.OrdersCount;
                    case "totalold":
                        format = format ?? "n2";
                        return m.TotalSalesRecurOld.Value ?? 0;
                    case "totalnew":
                        format = format ?? "n2";
                        return m.TotalSalesRecurNew.Value ?? 0;
                    case "totalcurnone":
                        format = format ?? "n2";
                        return m.TotalSalesNonRecur.Value ?? 0;
                    case "total":
                        format = format ?? "n2";
                        return m.TotalSales.Value ?? 0;
                    default:
                        return 0;
                }
            };
            #endregion

            var seq = new List<int>();
            var seqPrev = new List<int>();
            int minVal = 1, maxVal = new DateTime(year,month,1).AddMonths(1).AddDays(-1).Day;

            Enumerable.Range(minVal, maxVal).Action(x =>
            {
                seq.Add(year * 10000 + month * 100 + x);
                if (incPrevYear) seqPrev.Add((year - 1) * 10000 + month * 100 + x);
            });

            var chartData2 = items.Select(x => new { x.Year, x.Month, x.Day, Total = fSel(x) }).Concat(seq.Concat(seqPrev).Select(m => new { Year = m / 10000, Month = m / 100, Day = m % 100, Total = 0m }))
                .GroupBy(x => x.Year, (key, lst) => new { Year = key, Items = lst.GroupBy(z => z.Day).Select(z => z.OrderByDescending(w => w.Total).FirstOrDefault()).ToList() }).OrderBy(m => m.Year).ToList();
            var chartCategory2 = chartData2.SelectMany(x => x.Items.Select(w => w.Day)).Distinct().OrderBy(x => x).ToList();

            var chartData = chartData2.Select(x => new { name = string.Format("{0}", x.Year), data = x.Items.OrderBy(z => z.Day).Select(w => w.Total) });
            var chartCategory = chartCategory2.Select(x => string.Format("{0:00}", x));

            return JsonStatus("", true, null, x => x.Data = new { chartData, chartCategory, format });
        }

        #endregion

        #region Export

        public ActionResult Export(ODateTime fromdate, ODateTime todate, string type = null)
        {
            var recur = QParam.GetField<bool>("recur", false, true);
            var fileName = string.Format("MonthlySales-From{0:ddMMyyyy}-To{1:ddMMyyyy}.xls", (DateTime?)fromdate, (DateTime?)todate ?? DateTime.Now);
            var list = ListRaw();
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            ExportHelper.ToExcel(list, ref workbook, string.Format("{0} - {1}", fromdate, todate ?? new ODateTime(DateTime.Now)), list.SafeCount() < 500,
                recur
                    ? (type == "total"
                        ? new[] { "MonthYear", "TotalSalesNonRecur.Value", "TotalSalesRecurOld.Value", "TotalSalesRecurNew.Value", "TotalSales.Value" }
                        : (type == "count" 
                            ? new[] { "MonthYear", "SentCount", "CanceledCount", "CreditCount", "OrdersNonRecur", "OrdersRecurOld", "OrdersRecurNew", "OrdersCount" }
                            : new[] { "MonthYear", "SentCount", "CanceledCount", "CreditCount", "OrdersNonRecur", "OrdersRecurOld", "OrdersRecurNew", "TotalSalesNonRecur.Value", "TotalSalesRecurOld.Value", "TotalSalesRecurNew.Value", "TotalSales.Value" }))
                    : new[] { "MonthYear", "SentCount", "CanceledCount", "CreditCount", "TotalSales.Value" },
                null, null, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 1) return;
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                });

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion

        #region ExportDetail

        public ActionResult ExportDetail(int id)
        {
            var recur = QParam.GetField<bool>("recur", false, true);
            var fileName = string.Format("MonthlySalesDetail-{0:00}{1}.xls", id % 100, id / 100);
            var list = ListDetailRaw();
            list.ForEach(p => p.DayExport = (new DateTime(p.Year,p.Month,p.Day)).ToShortDateString());
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            ExportHelper.ToExcel(list, ref workbook, new ODateTime(new DateTime(id / 100, id % 100, 1)).GetMonthYearText(), list.SafeCount() < 500,
                !recur
                    ? new[] { "DayExport", "SentCount", "CanceledCount", "CreditCount", "TotalSales.Value" }
                    : new[] { "DayExport", "SentCount", "CanceledCount", "CreditCount", "OrdersNonRecur", "OrdersRecurOld", "OrdersRecurNew", "TotalSalesNonRecur.Value", "TotalSalesRecurOld.Value", "TotalSalesRecurNew.Value", "TotalSales.Value" },
                null, null, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 1) return;
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                });

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion
    } 
}