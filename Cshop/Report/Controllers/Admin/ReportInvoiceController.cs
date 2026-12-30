using System;
using System.Collections.Generic;
using System.Web.Mvc;
using System.Linq;
using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using System.Linq.Expressions;
using System.IO;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportInvoiceController : BaseController
    {
        public ReportInvoiceController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ODateTime fromdate, ODateTime todate, string currency)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.PaymentMethods = Mapper.Map<List<PaymentMethod>, List<PaymentMethodModel>>(
                DataService.GetAll<PaymentMethod>().Where(x => x.Id == 20 || x.AnyDepend(this)).ToList()).OrderBy(m => m.Id).ToList();
            ViewBag.Vats = VatMgr.GetAll(this);
            ViewBag.FromDate = fromdate;
            ViewBag.ToDate = todate;
 
            ViewBag.SingleCurrency = GetSettings().Hidden.SingleCurrency;
            ViewBag.Currency = currency ?? CurrencyMgr.Default.Code;

            ViewBag.Currencies = CurrencyMgr.GetAll(this, null, true)
                                .Select(x => x.GetRaw())
                                .Select(x => new SelectListItem() { Text = x.Name, Value = x.Code })
                                .ToList();

            return ClawView("Admin/ReportInvoicesIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            string sortField = "Id";
            var sortDir = SortDirection.Ascending;
            int totalRows;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(request.Page, request.PageSize, out totalRows, sortField, sortDir, false);

            return JsonEx(new DataSourceResult() { Data = items.Item1, Total = totalRows });
        }

        private System.Tuple<List<ReportInvoiceModel>, List<ReportInvoiceSummaryModel>> ListRaw()
        {
            int totalRows;
            return ListRaw(1, int.MaxValue, out totalRows);
        }

        private System.Tuple<List<ReportInvoiceModel>, List<ReportInvoiceSummaryModel>> ListRaw(int pageIndex, int pageSize, out int totalRows, 
            string sortField = "Id", SortDirection sortDir = SortDirection.Ascending, bool totalSummary = true)
        {
            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false);
            var currency = QParam.GetField<string>("currency", false);
            var type = QParam.GetField<byte>("type", false);

            return ReportMgr.ReportInvoice(this, fromdate, todate, currency, pageIndex, pageSize, out totalRows, sortField, sortDir, totalSummary, type == 0 ? (byte?)null : type);
        }

        #endregion

        #region EditInvoice

        [ValidateInput(false)]
        public ActionResult EditInvoice(int id, string mode, string lang)
        {
            var obj = InvoiceMgr.GetDom(this, id);
            return RedirectToAction("Input", "Order", new {id = obj == null ? 0 : obj.Order.Id, mode, lang});
        }

        #endregion

        #region Export2Excel

        public ActionResult Export2Excel(bool accounting, string currency, ODateTime fromdate, ODateTime todate, byte? type, bool showAllColumn = false)
        {
            var settings = SettingsBiz.GetSettings();
            var fileName = "ReportInvoice-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var vats = VatMgr.GetAll(this).Select(x => new { x.Id, x.Name, Value = (decimal)x.Value }).ToList();
            var paymentMethods = Mapper.Map<List<PaymentMethod>, List<PaymentMethodModel>>(
                DataService.GetAll<PaymentMethod>().Where(x => x.Id == 20 || x.AnyDepend(this)).ToList()).OrderBy(m => m.Id).ToList();
            var param = Expression.Parameter(typeof(ReportInvoiceModel), "x");  
            var fieldDic = typeof(ReportInvoiceModel).GetProperties()
                .ToDictionary(x => x.Name.ToLower(), x => Expression.Lambda(Expression.Property(param, x), param));
            var incVatTxt = ModExtensions.GetDisplayName<ReportInvoiceModel, string>(m => m.IncVat);

            for (var i = 0; i < paymentMethods.Count; i++)
            {
                var exprIdx = typeof(ReportInvoiceModel).ToExpression("PaymentMethods", i, param);
                fieldDic.Add(string.Format("PaymentMethods[{0}].Total.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "Total"), "Value"), param));
            }

            for (var i = 0; i < vats.Count; i++)
            {
                var exprIdx = typeof(ReportInvoiceModel).ToExpression("Vats", i, param);
                fieldDic.Add(string.Format("Vats[{0}].Total3.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "Total3"), "Value"), param));
            }

            for (var i = 0; i < vats.Count; i++)
            {
                var exprIdx = typeof(ReportInvoiceModel).ToExpression("Vats", i, param);
                fieldDic.Add(string.Format("Vats[{0}].Total2.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "Total2"), "Value"), param));
            }

            var fields = new List<string>() { "Id", "OrderId", "CreatedDateTxt", "Credited", "GiftCardSales.Value" }; //"OrderTotal", 

            fields.AddRange(paymentMethods.Select((x, i) => string.Format("PaymentMethods[{0}].Total.Value", i)));

            if (!accounting) fields.AddRange(new[] { "PaymentCost.Value", "ShippingCost.Value" });
            else fields.AddRange(new[] { "PaymentCost.Value", "ShippingCost.Value" });

            fields.AddRange(vats.Select((x, i) => string.Format("Vats[{0}].Total3.Value", i)));
            fields.AddRange(vats.Select((x, i) => string.Format("Vats[{0}].Total2.Value", i)));
            fields.Add("OrderTotalNoVAT.Value");

            if (!settings.Hidden.SingleCurrency) fields.Add("Currency");

            fields.Where(x => !fieldDic.ContainsKey(x.ToLower())).Action(x => fieldDic.Add(x.ToLower(),
                Expression.Lambda(typeof (ReportInvoiceModel).ToExpression(x, param), param)));

            var maxNumColIndex = fields.Count - (settings.Hidden.SingleCurrency ? 0 : 1) - 1;
            var list = ListRaw();
                      
            List<ReportInvoiceModel> sumInfos = list.Item1.Where(x => x.Id == 0).ToList();
            var lst1 = list.Item1.Where(x => x.Id != 0).ToList();
            var lst2 = list.Item2;

            if (accounting)
            {
                lst1.Action(x => x.PaymentMethods.Where(z => z.Total.Value != null).Action(z => z.Total += x.PaymentCost + x.ShippingCost));
                lst2.Action(x => x.TotalExclVat += x.TotalPaymentExc + x.TotalShippingExc);
                sumInfos.Action(x => x.PaymentMethods.Action((z, i) => z.Total = lst1.Sum(w => (decimal)w.PaymentMethods[i].Total)));
            }

            ICellStyle numStyle = null, defStyle = null;
            var ret = ExportHelper.ToExcel(lst1, fields.ToArray(), fieldDic, null, (workbook, sheet, cell) =>
                {
                    #region Formating

                    if (cell.ColumnIndex < 4 || cell.ColumnIndex > maxNumColIndex)
                    {
                        defStyle = defStyle ?? cell.CellStyle;
                        return;
                    }
                    if (numStyle == null)
                    {
                        numStyle = workbook.CreateCellStyle();
                        numStyle.BorderLeft = numStyle.BorderRight = numStyle.BorderTop = numStyle.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                    #endregion
                }, 4, (6 + 2*vats.Count)*list.Item2.Count + sumInfos.Count + 2, (workbook, sheet, topRows, bottomRows) =>
                {
                    #region Formating
                    
                    foreach (var topRow in topRows)
                        sheet.AddMergedRegion(new CellRangeAddress(topRow.RowNum, topRow.RowNum, 0, topRow.Cells.Count - 1));

                    topRows[0].Cells[0].CellStyle.Alignment = HorizontalAlignment.Left;
                    topRows[0].Cells[0].CellStyle.GetFont(workbook).Boldweight = (short)FontBoldWeight.Bold;
                    topRows[0].Cells[0].CellStyle.GetFont(workbook).FontHeightInPoints = 14;
                    topRows[2].Cells[0].CellStyle.GetFont(workbook).Boldweight = (short)FontBoldWeight.Bold;
                    topRows[2].Cells[0].CellStyle.GetFont(workbook).FontHeightInPoints = 14;
                    topRows[2].Cells[0].CellStyle.Alignment = HorizontalAlignment.CenterSelection;

                    for (int i = 0; i < bottomRows.Length; i++)
                    {
                        var css = bottomRows[i].Cells[0].CellStyle;
                        var font = css.GetFont(workbook);
                        font.Boldweight = (short)FontBoldWeight.Bold;
                        font.Color = NPOI.HSSF.Util.HSSFColor.Grey80Percent.Index;
                        if (i < bottomRows.Length - 2)
                        {
                            css.Alignment = HorizontalAlignment.Right;
                            sheet.AddMergedRegion(new CellRangeAddress(bottomRows[i].RowNum, bottomRows[i].RowNum, 0, 3));
                        }
                        else sheet.AddMergedRegion(new CellRangeAddress(bottomRows[i].RowNum, bottomRows[i].RowNum, 0, bottomRows[i].Cells.Count - 1));
                        if (i >= sumInfos.Count) css.FillPattern = FillPattern.NoFill;
                        if (!settings.Hidden.SingleCurrency & defStyle != null)
                            bottomRows[i].Cells[maxNumColIndex + 1].CellStyle = defStyle;
                    }

                    #endregion

                    if(!showAllColumn) sheet.SetColumnHidden(fields.IndexOf("OrderTotalNoVAT.Value"), true);
                    const int payColB = 5;

                    for (var k = 0; k < paymentMethods.Count; k++)
                        if (!showAllColumn && lst1.All(x => (x.PaymentMethods[k].Total.Origin ?? 0) == 0)) sheet.SetColumnHidden(payColB + k, true);
                    
                    for (var k = 0; k < vats.Count; k++)
                        if (!showAllColumn && lst1.All(x => (x.Vats[k].Total3.Origin ?? 0) == 0)) sheet.SetColumnHidden(payColB + paymentMethods.Count + k + 2, true);

                    for (var k = 0; k < vats.Count; k++)
                        if (!showAllColumn && lst1.All(x => (x.Vats[k].Total2.Origin ?? 0) == 0)) sheet.SetColumnHidden(payColB + vats.Count + paymentMethods.Count + k + 2, true);

                    topRows[0].Cells[0].SetCellValue(settings.General.SafeProp(x => x.StoreName));
                    topRows[2].Cells[0].SetCellValue(string.Format(Report.StringTable.ReportInvoiceTitle, fromdate, todate ?? new ODateTime(DateTime.Now))
                        + string.Format("{0} {1}", Report.StringTable.ReportOrderType, (type ?? 0) == 0 ? "All".ModLocalize() : typeof(OrderType).LocalizeEnumValue(type ?? 0)));

                    #region Total
                    for (int i = 0; i < sumInfos.Count; i++)
                    {
                        var cols = bottomRows[i].Cells;
                        cols[0].SetCellValue(Report.StringTable.RptTotal);
                        cols[payColB - 1].SetCellValue(sumInfos[i].GiftCardSales.Value.ToExcelNumber());
                        //cols[payColStart].SetCellValue(sumInfos[i].OrderTotal.ToStringSafe());
                        for (var k = 0; k < paymentMethods.Count; k++)
                        {
                            if (i == 0) sheet.GetRow(topRows.Length).Cells[payColB + k].SetCellValue(paymentMethods[k].Name + " " + incVatTxt);
                            cols[payColB + k].SetCellValue(sumInfos[i].PaymentMethods[k].Total.Value.ToExcelNumber());
                        } 
                        for (var k = 0; k < vats.Count; k++)
                        {
                            if (i == 0) sheet.GetRow(topRows.Length).Cells[payColB + paymentMethods.Count + k + 2].SetCellValue(string.Format(StringTable.RptVatTotalExc, (double)vats[k].Value * 100));
                            var kTotal3 = lst1.Sum(m => m.Vats.Sum(z => z.Value == vats[k].Value ? z.Total3 : 0));
                            cols[payColB + paymentMethods.Count + k + 2].SetCellValue(kTotal3.ToExcelNumber());  //sumInfos[i].Vats[k].Total3.Value
                        }
                        for (var k = 0; k < vats.Count; k++)
                        {
                            if (i == 0) sheet.GetRow(topRows.Length).Cells[payColB + vats.Count + paymentMethods.Count + k + 2].SetCellValue(string.Format("{0}% {1}", (double)vats[k].Value * 100, StringTable.RptVat));
                            var kTotal2 = lst1.Sum(m => m.Vats.Sum(z => z.Value == vats[k].Value ? z.Total2 : 0));
                            cols[payColB + vats.Count + paymentMethods.Count + k + 2].SetCellValue(kTotal2.ToExcelNumber());  //sumInfos[i].Vats[k].Total2.Value
                        }
                        cols[payColB + 2 + paymentMethods.Count + 2*vats.Count].SetCellValue(sumInfos[i].OrderTotalNoVAT.Value.ToExcelNumber());
                        if (!accounting || true)
                        {
                            cols[payColB + 2 - 2 + paymentMethods.Count /*+ vats.Count - 1*/].SetCellValue(sumInfos[i].PaymentCost.Value.ToExcelNumber());
                            cols[payColB + 3 - 2 + paymentMethods.Count /*+ vats.Count - 1*/].SetCellValue(sumInfos[i].ShippingCost.Value.ToExcelNumber());
                        }
                        if (!settings.Hidden.SingleCurrency)
                            cols[payColB + 2 + (accounting ? 0 : 2) + paymentMethods.Count + vats.Count - 1].SetCellValue(sumInfos[i].Currency);
                    } 
                    #endregion

                    #region Summary
                    for (int i = 0; i < lst2.Count; i++)
                    {
                        var offset = sumInfos.Count + (6 + vats.Count)*i;
                        var colVal = 4;

                        while (colVal + 1 < fields.Count && sheet.IsColumnHidden(colVal)) colVal++;

                        for (var k = 0; k < vats.Count; k++)
                        {
                            var rw = bottomRows[1 + k + offset];
                            if (sheet.IsColumnHidden(payColB + vats.Count + paymentMethods.Count + k + 2)) rw.Height = 0;
                            else
                            {
                                var kTotal2 = lst1.Sum(m => m.Vats.Sum(z => z.Value == vats[k].Value ? z.Total2 : 0));
                                rw.Cells[0].SetCellValue(string.Format("{0} ({1}%) {2}", StringTable.RptTotal, (double)vats[k].Value*100, StringTable.RptVat));
                                rw.Cells[colVal].SetCellValue(kTotal2.ToExcelNumber()); //lst2[i].Vats[k].Total2.Value
                            }
                        }

                        for (var k = 0; k < vats.Count; k++)
                        {
                            var rw = bottomRows[3 + vats.Count + k + offset];
                            if (sheet.IsColumnHidden(payColB + paymentMethods.Count + k + 2)) rw.Height = 0;
                            else
                            {
                                var kTotal3 = lst1.Sum(m => m.Vats.Sum(z => z.Value == vats[k].Value ? z.Total3 : 0));
                                rw.Cells[0].SetCellValue(string.Format(StringTable.RptVatTotalExc, (double)vats[k].Value * 100));
                                rw.Cells[colVal].SetCellValue(kTotal3.ToExcelNumber()); //lst2[i].Vats[k].Total3.Value
                            }
                        }

                        bottomRows[1 + vats.Count + offset].Cells[0].SetCellValue(lst2[i].GetDisplayName(m => m.TotalPayment));
                        bottomRows[1 + vats.Count + offset].Cells[colVal].SetCellValue(lst2[i].TotalPayment.Value.ToExcelNumber()); 
                        bottomRows[2 + vats.Count + offset].Cells[0].SetCellValue(lst2[i].GetDisplayName(m => m.TotalShipping));
                        bottomRows[2 + vats.Count + offset].Cells[colVal].SetCellValue(lst2[i].TotalShipping.Value.ToExcelNumber()); 
                        //bottomRows[3 + vats.Count + offset].Cells[0].SetCellValue(lst2[i].GetDisplayName(m => m.TotalExclVat));
                        //bottomRows[3 + vats.Count + offset].Cells[colVal].SetCellValue(lst2[i].TotalExclVat.Value.ToExcelNumber());
                        bottomRows[3 + 2*vats.Count + offset].Cells[0].SetCellValue(lst2[i].GetDisplayName(m => m.Total));
                        bottomRows[3 + 2*vats.Count + offset].Cells[colVal].SetCellValue(lst2[i].Total.Value.ToExcelNumber());
                        bottomRows[4 + 2*vats.Count + offset].Cells[0].SetCellValue(lst2[i].GetDisplayName(m => m.TotalGiftCardSales));
                        bottomRows[4 + 2*vats.Count + offset].Cells[colVal].SetCellValue(lst2[i].TotalGiftCardSales.Value.ToExcelNumber());
                        for (int k = 1; k < 6 + 2*vats.Count && !settings.Hidden.SingleCurrency; k++)
                        {
                            bottomRows[k + offset].Cells[payColB + 2 + (accounting ? 0 : 2) + paymentMethods.Count + 2*vats.Count - 1].SetCellValue(lst2[i].Currency);
                        }
                    } 
                    #endregion

                    bottomRows.Last().Cells[0].SetCellValue(Report.StringTable.ReportGeneratedDate + " " + new ODateTime(DateTime.Now));

                }, lst1.SafeCount() < 500, string.Format("{0} - {1}", fromdate, todate ?? new ODateTime(DateTime.Now)));

            return File(ret, "application/vnd.ms-excel", fileName);
        }

        #endregion

        #region Export2Pdf

        public ActionResult Export2Pdf(bool accounting, string currency, ODateTime fromdate, ODateTime todate, string lang, bool pdf = false, string t = null)
        {
            if (pdf)
            {
                var doc = PrintToPdf(this.RenderToString("Export2Pdf", new { lang, currency, fromdate, todate, pdf = false}, false, Controller));

                return File(doc.GetStream(), "application/pdf",
                    string.Format("InvoiceReport-{0}.pdf", DateTime.Now.ToString("ddMMyyyyHHmmss")));
            }

            var list = ListRaw();
            return ClawView("Admin/Pdf-InvoiceReport.cshtml", list);
        }

        #endregion
    } 
}