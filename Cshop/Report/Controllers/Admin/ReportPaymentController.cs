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
using NPOI.SS.Util;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportPaymentController : BaseController
    {
        public ReportPaymentController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ODateTime fromdate, ODateTime todate, string currency)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.FromDate = fromdate;
            ViewBag.ToDate = todate;
            ViewBag.Currency = currency ?? CurrencyMgr.Default.Code;

            ViewBag.Currencies = CurrencyMgr.GetAll(this, null, true)
                                .Select(x => x.GetRaw())
                                .Select(x => new SelectListItem() { Text = x.Name, Value = x.Code })
                                .ToList();

            return ClawView("Admin/ReportPaymentsIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            int totalRows;
            var sortField = "Id";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false);
            var currency = QParam.GetField<string>("currency", false);

            var items = ReportMgr.ReportPayment(this, fromdate, todate, currency, request.Page, request.PageSize,
                out totalRows, sortField, sortDir);

            return JsonEx(new DataSourceResult() { Data = items, Total = totalRows });
        }

        #endregion

        #region Export

        public ActionResult Export(ODateTime fromdate, ODateTime todate, string currency)
        {
            int totalRows;
            var settings = SettingsBiz.GetSettings();
            var fileName = string.Format("PaymentReport-From{0:ddMMyyyy}-To{1:ddMMyyyy}.xls", (DateTime?)fromdate, (DateTime?)todate ?? DateTime.Now);
            var fields = new List<string>(){ "MonthYear", "PaymentMethodName", "TotalSalesExclVat.Value", "TotalVat.Value", "TotalSalesInclVat.Value" };
            var list = ReportMgr.ReportPayment(this, fromdate, todate, currency, 1, int.MaxValue, out totalRows);
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null, nomStyle = null; 
            var sumInfos = list.Where(x => x.Id == 0).ToList();
            var list1 = list.Where(x => x.Id != 0).ToList();

            ExportHelper.ToExcel(list1, ref workbook, string.Format("{0} - {1}", fromdate, todate ?? new ODateTime(DateTime.Now)), list.SafeCount() < 500,
                (settings.Hidden.SingleCurrency ? fields : fields.Concat(new[] { "Currency" })).ToArray(),
                null, null, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 2 || cell.ColumnIndex > 4)
                    {
                        if (nomStyle == null && cell.ColumnIndex < 2) nomStyle = cell.CellStyle;
                        return;
                    }
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                }, 0, sumInfos.Count, (workbk, sheet, topRows, bottomRows) =>
                {
                    for (int i = 0; i < bottomRows.Length; i++)
                    {
                        var css = bottomRows[i].Cells[0].CellStyle;
                        var font = css.GetFont(workbk);
                        font.Boldweight = (short)FontBoldWeight.Bold;
                        font.Color = NPOI.HSSF.Util.HSSFColor.Grey80Percent.Index;
                        css.Alignment = HorizontalAlignment.Right;
                        sheet.AddMergedRegion(new CellRangeAddress(bottomRows[i].RowNum, bottomRows[i].RowNum, 0, 1));
                        if (i >= sumInfos.Count) css.FillPattern = FillPattern.NoFill;
                        if (bottomRows[i].Cells.Count > 5) bottomRows[i].Cells[5].CellStyle = nomStyle;
                    }

                    for (int i = 0; i < sumInfos.Count; i++)
                    {
                        var cols = bottomRows[i].Cells;
                        cols[0].SetCellValue(Report.StringTable.RptTotal);
                        cols[2].SetCellValue(sumInfos[i].TotalSalesExclVat.Value.ToExcelNumber());
                        cols[3].SetCellValue(sumInfos[i].TotalVat.Value.ToExcelNumber());
                        cols[4].SetCellValue(sumInfos[i].TotalSalesInclVat.Value.ToExcelNumber());
                        if (cols.Count > 5) cols[5].SetCellValue(sumInfos[i].Currency);
                    }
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