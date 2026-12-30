using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Claw.Modules.Eshop.Report;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using Lucene.Net.Search.Function;
using NHibernate.Exceptions;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using BorderStyle = NPOI.SS.UserModel.BorderStyle;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportZController : BaseController
    {
        public ReportZController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ODateTime fromdate, ODateTime todate)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.FromDate = fromdate;
            ViewBag.ToDate = todate;

            return ClawView("Admin/ZReportsIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportCustModel.SearchModel searchInfo)
        {
            TrimReq(request);

            string sortField = "ReportId";
            var sortDir = SortDirection.Descending;
            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false);
            int totalRows;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(null, fromdate, todate, request.Page, request.PageSize, out totalRows, sortField, sortDir);

            var items2 = ReportMgr.ReportZT(this,fromdate, todate);

            return JsonEx(new DataSourceResult() { Data = items2, Total = totalRows });
        }

        private List<ZReportModel> ListRaw(int? id, DateTime? fromdate, DateTime? todate, int pageIndex, int pageSize, out int totalRows, 
            string sortField = "ReportId", SortDirection sortDir = SortDirection.Ascending)
        {
            var items = ReportMgr.ReportZ(this, id, fromdate, todate, pageIndex, pageSize, out totalRows, sortDir, sortField);

            return items;
        }

        #endregion

        #region Input
        [ValidateInput(false)]
        public ActionResult Input(int id, string lang, string optlang, string mode)
        {
            int total;
            var obj = ReportMgr.ReportZ(this, id, null, null, 1, int.MaxValue, out total).FirstOrDefault();

            ViewBag.Languages = LanguageMgr.GetAll();
            ViewBag.Settings = GetSettings();

            if (obj == null) obj = new ZReportModel() {Details = new List<ZReportDetailModel>()};
            else obj.ComputeDetailSum();

            return ClawView("Admin/ZReportsEdit.cshtml", obj);
        }
        #endregion

        #region Export

        public ActionResult Export(int? id, ODateTime fromdate, ODateTime todate)
        {
            int total;
            var fileName = "ZReport-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

            #region fields
            var fields = new List<string>() { 
                "TitleFromLastReport","TransactionNumber","WrongTransactionNumber","RebatedTransactionNumber",
                "GiftcardTransactionNumber","FakturaTransactionNumber", "CreditcardTransactionNumber", "CashTransactionNumber",
                "SplitTransactionNumber", "SellGiftcardTransactionNumber", "OfflineTransactionNumber",
                "EmptyStrs[0]","TitleTotalSales","TotalExc","TotalVAT","TotalInc",
                "EmptyStrs[1]","TitlePaymentGiftcard","TotalExcGiftcard","TotalVATGiftcard","TotalIncGiftcard",   
                "EmptyStrs[2]", "TitlePaymentFaktura","TotalExcFaktura","TotalVATFaktura","TotalIncFaktura",
                "EmptyStrs[3]","TitlePaymentCreditcard","TotalExcCreditcard", "TotalVATCreditcard","TotalIncCreditcard",
                "EmptyStrs[4]","TitlePaymentCash","StartCashHolding","TotalExcCash","TotalVATCash","TotalIncCash","ExpectedCashHoldingTotal",
                "ActualCashHoldingTotal",
                "TotalAddedCash","AddedCashNumber","TotalTakeOutCash","TakeOutCashNumber","OpenCashDrawerNumber","EndTakeOutTotal",
                "NextStartCashHolding","CashHoldingNote","TotalRoundingUp",
                "TotalRemit", "RemitTransactionNumber","TotalPaidByRemit","TransactionPaidByRemit","TotalSellGiftcard",
                //"CashSlipInfo", "TotalCashSale","TotalCashPetty","TotalCashSlip",
                "EmptyStrs[6]","TitleDetails", 
            }; 
            #endregion
            
            var iBCate = fields.Count;
            var dicCate = new Dictionary<int,string>();
            var param = Expression.Parameter(typeof(ZReportModel), "x");
            var fieldDic = typeof(ZReportModel).GetProperties()
                .ToDictionary(x => x.Name.ToLower(), x => Expression.Lambda(Expression.Property(param, x), param));
            bool showCashHolding = false, showRemit = false, showRecon = false, showCash = false, showCreditcard = false, showGiftcard = false, showFaktura = false;
            var list = ListRaw(id, fromdate, todate, 1, int.MaxValue, out total).Action(x =>
            {
                //x.ComputeDetailSum();
                if (x.Details != null)
                    x.Details.Where(z => z.CategoryId != 0 && !z.CategoryName.IsNullOrEmpty() && !dicCate.ContainsKey(z.CategoryId ?? 0))
                        .Action(z => dicCate.Add(z.CategoryId ?? 0, z.CategoryName));

                showCashHolding |= x.ShowCashHolding;showRemit |= x.ShowRemit;showRecon |= x.ShowRecon;showCash |= x.ShowCash;
                showCreditcard |= x.ShowCreditcard;showGiftcard |= x.ShowGiftcard;showFaktura |= x.ShowFaktura;               
            });

            #region HiddenCols

            List<int> hidCashHoldColIdxs = new[] { "StartCashHolding", "ExpectedCashHoldingTotal", "ActualCashHoldingTotal", "CashHoldingNote" }
                .Select(x => fields.IndexOf(x)).ToList();
            var hiddenCols = new List<string>() { "OfflineTransactionNumber",  "SellGiftcardTransactionNumber", };

            if (!showCashHolding) hiddenCols.AddRange(new[] { "StartCashHolding", "ExpectedCashHoldingTotal", "ActualCashHoldingTotal", "CashHoldingNote" });
            if (!showRemit) hiddenCols.AddRange(new[] { "TotalRemit", "RemitTransactionNumber", "TotalSellGiftcard", "TotalPaidByRemit", "TransactionPaidByRemit" });
            //if (!showRecon) hiddenCols.AddRange(new[] {"EmptyStrs[5]", "ReconTransaction", "ReconSum", "ReconInfo" });
            if (!showCash) hiddenCols.AddRange(new[] { "EmptyStrs[4]", "TitlePaymentCash", "TotalExcCash", "TotalVATCash", "TotalIncCash" });
            if (!showCreditcard) hiddenCols.AddRange(new[] { "EmptyStrs[3]", "TitlePaymentCreditcard", "TotalExcCreditcard", "TotalVATCreditcard", "TotalIncCreditcard" });
            if (!showGiftcard) hiddenCols.AddRange(new[] { "EmptyStrs[1]", "TitlePaymentGiftcard", "TotalExcGiftcard", "TotalVATGiftcard", "TotalIncGiftcard" });
            if (!showFaktura) hiddenCols.AddRange(new[] { "EmptyStrs[2]", "TitlePaymentFaktura", "TotalExcFaktura", "TotalVATFaktura", "TotalIncFaktura" });

            #endregion 

            #region Details

            var cateIds = dicCate.OrderBy(x => x.Value).Select(x => x.Key).ToList();
            list.Action(x =>
            {
                var lst = new List<ZReportDetailModel>(dicCate.Count);
                for (var i = 0; i < cateIds.Count; i++)
                {
                    var cateId = cateIds[i];
                    var d = x.Details == null ? null : x.Details.FirstOrDefault(z => z.CategoryId == cateId);
                    lst.Add(d ?? new ZReportDetailModel()
                    {
                        CategoryId = cateId,
                        CategoryName = dicCate[cateId],
                        TotalExc = new OMoney(),
                        TotalVAT = new OMoney(),
                        TotalInc = new OMoney()
                    });
                }
                x.Details = lst;
            });

            cateIds.Action((o, i) =>
            {
                fields.Add(string.Format("Details[{0}].TotalExc.Value", i));
                fields.Add(string.Format("Details[{0}].TotalVAT.Value", i));
                fields.Add(string.Format("Details[{0}].TotalInc.Value", i));
            });

            #endregion

            #region AddCate2Cols

            for (var i = 0; i < cateIds.Count; i++)
            {
                var exprIdx = typeof(ZReportModel).ToExpression("Details", i, param);
                fieldDic.Add(string.Format("Details[{0}].TotalExc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalExc"), "Value"), param));
                fieldDic.Add(string.Format("Details[{0}].TotalVAT.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalVAT"), "Value"), param));
                fieldDic.Add(string.Format("Details[{0}].TotalInc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalInc"), "Value"), param));
            }

            #endregion

            #region SUM

            DateTime dateMin = DateTime.MinValue, dateMax = DateTime.MinValue;
            if (list.Count > 1)
            {
                dateMin = (DateTime)list[0].ReportDate; dateMax = (DateTime)list[0].ReportDate;
                var props = typeof(ZReportModel).GetProperties()
                    .Where(x => x.PropertyType.InList(typeof(int?), typeof(OMoney)))
                    .ToList();
                var sum = new ZReportModel()
                {
                    Details = list[0].Details.Select(x => new ZReportDetailModel()
                    {
                        CategoryId = x.CategoryId,
                        CategoryName = x.CategoryName,
                        TotalExc = 0,
                        TotalVAT = 0,
                        TotalInc = 0,
                    }).ToList()
                };

                Func<Type, object, object, object> fPlus = (type, a, b) =>
                {
                    if (a == null || b == null) return a ?? b;

                    if (type == typeof(int?)) return (int?)a + (int?)b;
                    else return new OMoney((decimal)(OMoney)a + (decimal)(OMoney)b);
                };

                foreach (var itm in list)
                {
                    if (dateMin > itm.ReportDate) dateMin = (DateTime)itm.ReportDate;
                    if (dateMax < itm.ReportDate) dateMax = (DateTime)itm.ReportDate;
                    foreach (var prop in props)
                        prop.SetValue(sum, fPlus(prop.PropertyType, prop.GetValue(sum), prop.GetValue(itm)));
                    for (int k = 0; k < sum.Details.Count; k++)
                    {
                        sum.Details[k].TotalExc = (decimal)sum.Details[k].TotalExc + (decimal)itm.Details[k].TotalExc;
                        sum.Details[k].TotalVAT = (decimal)sum.Details[k].TotalVAT + (decimal)itm.Details[k].TotalVAT;
                        sum.Details[k].TotalInc = (decimal)sum.Details[k].TotalInc + (decimal)itm.Details[k].TotalInc;
                    }
                }

                sum.OrgNum = list[0].OrgNum;
                sum.ShopWeb = list[0].ShopWeb;
                sum.ShopName = list[0].ShopName;
                sum.ShopAddress = list[0].ShopAddress;
                sum.CashRegisterNumber = list[0].CashRegisterNumber;
                sum.StartCashHolding = 0;
                sum.ExpectedCashHoldingTotal = 0;
                sum.ActualCashHoldingTotal = 0;

                list.Add(sum);
            }

            #endregion

            var reconFields = new[] { "EmptyStrs[5]", "TitleRecon", "ReconTransaction", "ReconSum", "ReconInfo" };
            fields.AddRange(reconFields);
            var reconFieldIdx = reconFields.Select(x => fields.IndexOf(x)).ToArray();

            for (var i = 0; i < new ZReportModel().EmptyStrs.Length; i++)
                fieldDic.Add(string.Format("EmptyStrs[{0}]", i).ToLower(), Expression.Lambda(typeof(ZReportModel).ToExpression("EmptyStrs", i, param), param));

            var hiddenColIdxs = hiddenCols.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var nonNums = new[]
            {
                "ReconInfo", "ReconTransaction", "ReconSum", "CashSlipInfo", "CashHoldingNote",
                "TitleFromLastReport", "TitleTotalSales",  "TitlePaymentFaktura","TitlePaymentGiftcard","TitlePaymentCreditcard" ,"TitlePaymentCash" ,
                "TitleDetails", "TitleRecon",
            }.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var boldCols = new[]
            {
                "TitleFromLastReport", "TitleTotalSales",  "TitlePaymentFaktura","TitlePaymentGiftcard","TitlePaymentCreditcard" ,"TitlePaymentCash" ,"TitleDetails",
                "TotalInc", "TotalIncCreditcard", "TotalIncGiftcard", "TotalIncFaktura", "TotalIncCash","TotalRoundingUp", "TitleRecon",
            }.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);

            const int topRows = 7;
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null, boldStyle = null, boldNumStyle = null;
            ExportHelper.ToExcelR2S(list, ref workbook, itm => itm.Id == 0 ? "SUM" : string.Format("{0} - {1}", itm.ReportDate, itm.ReportId), fields.ToArray(), fieldDic, null, 
                (workbk, sheet, cell) =>
                {
                    #region BoldStyle
                    if (cell.ColumnIndex <= 1 && boldCols.ContainsKey(cell.RowIndex - topRows))
                    {
                        if (boldStyle == null)
                        {
                            var fnt = workbk.CreateFont();
                            boldStyle = workbk.CreateCellStyle();
                            boldStyle.CloneStyleFrom(cell.CellStyle);
                            boldStyle.SetFont(fnt);
                            fnt.Boldweight = (short)FontBoldWeight.Bold;
                            fnt.FontHeightInPoints += 1;
                        }
                        if (boldNumStyle == null)
                        {
                            boldNumStyle = workbk.CreateCellStyle();
                            boldNumStyle.CloneStyleFrom(boldStyle);
                            boldNumStyle.Alignment = HorizontalAlignment.Right;
                        }
                        cell.CellStyle = cell.ColumnIndex == 0 ? boldStyle : boldNumStyle;
                        if (cell.ColumnIndex == 1 && !nonNums.ContainsKey(cell.RowIndex - topRows)) cell.SetCellType(CellType.Numeric);
                        return;
                    } 
                    #endregion

                    if (cell.ColumnIndex < 1 || nonNums.ContainsKey(cell.RowIndex - topRows)) return;

                    #region NumStyle
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.CloneStyleFrom(cell.CellStyle);
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric); 
                    #endregion
                }, 
                (wrkbook, sheet, itm, isHdr, rowNum) =>
                {
                    if (isHdr)
                    {
                        for (int k = 0; k < topRows; k++)
                        {
                            sheet.CreateRow(k);
                            sheet.AddMergedRegion(new CellRangeAddress(k, k, 0, 1));
                        }
                        sheet.GetRow(0).CreateCell(0).SetCellValue(itm.ShopName);
                        sheet.GetRow(1)
                            .CreateCell(0)
                            .SetCellValue(string.Format("{0}: {1}", itm.GetDisplayName(m => m.OrgNum), itm.OrgNum));
                        sheet.GetRow(2).CreateCell(0).SetCellValue(itm.ShopAddress);
                        sheet.GetRow(3).CreateCell(0).SetCellValue(itm.ShopWeb);
                        sheet.GetRow(4).CreateCell(0).SetCellValue(itm.ReportBy);
                        sheet.GetRow(5).CreateCell(0).SetCellValue(itm.Id == 0
                            ? string.Format(
                                "zreport summarized date range".ModLocalize("Summarized report for {0} - {1}"),
                                new ODateTime(dateMin), new ODateTime(dateMax))
                            : string.Format("{0}: {1}, {2}", itm.GetDisplayName(m => m.ReportId), itm.Id,
                                itm.ReportDate.TextF));
                    }
                    else
                    {
                        foreach (var k in (itm.ShowRecon 
                            ? (itm.ReconInfo.IsNullOrEmpty() ? new[] {reconFieldIdx[4]} : new[] { reconFieldIdx[2], reconFieldIdx[3] }) : reconFieldIdx))
                            sheet.GetRow(k + topRows).ZeroHeight = true;

                        if (!itm.ReconInfo.IsNullOrEmpty())
                        {
                            var rw = sheet.GetRow(reconFieldIdx[4] + topRows);
                            sheet.AddMergedRegion(new CellRangeAddress(rw.RowNum, rw.RowNum, 0, 2));
                            rw.GetCell(1).SetCellValue("");
                            rw.GetCell(0).SetCellValue("\r\n" + itm.ReconInfo);
                            rw.Height *= (short)(itm.ReconInfo.Split(new[] { '\n' }).Length*0.45 + 1);

                            var style = wrkbook.CreateCellStyle();
                            style.CloneStyleFrom(rw.GetCell(0).CellStyle);
                            style.VerticalAlignment = VerticalAlignment.Top;
                            style.Indention = 1;
                            rw.GetCell(0).CellStyle = style;
                        }

                        foreach (var k in hiddenColIdxs.Keys) sheet.GetRow(k + topRows).ZeroHeight = true;

                        if (itm.ShowCashHolding)
                        {
                            if (itm.CashHoldingNote.IsNullOrEmpty()) sheet.GetRow(hidCashHoldColIdxs.Last() + topRows).ZeroHeight = true;
                        }
                        else foreach (var k in hidCashHoldColIdxs) sheet.GetRow(k + topRows).ZeroHeight = true;

                        for (var k = 0; k < cateIds.Count; k++)
                        {
                            var zeroCount = 0;
                            for (var w = 0; w < 3; w++)
                            {
                                var cells = sheet.GetRow(iBCate + k*3 + w + topRows).Cells;
                                cells[0].SetCellValue(string.Format("{0} ({1})", dicCate[cateIds[k]], cells[0].StringCellValue));
                                if (cells[1] == null || cells[1].NumericCellValue.Equals(0))
                                    zeroCount++;
                            }

                            if(zeroCount == 3)
                                for (var w = 0; w < 3; w++) sheet.GetRow(iBCate + k*3 + w + topRows).ZeroHeight = true;
                        }
                    }
                    return isHdr ? topRows : 0;
                }, "EmptyStrs");

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion

        #region ExportZt

        public ActionResult ExportZt(ODateTime fromdate, ODateTime todate, byte type)
        {
            int total;
            var fileName = "Zt-report-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

            #region Fields
            var fields = new List<string>() {
                "EmptyStrs[0]", "RegisterTxt"
            };
            #endregion

            var settings = Helper.SettingsBiz.GetSettings();
            var dicPay = new Dictionary<int, string>();
            var dicVat = VatMgr.GetAll(this, true).ToDictionary(m => (decimal)m.Value.Value, m => m.Name);//new Dictionary<decimal, string>();
            var param = Expression.Parameter(typeof(ZTreportModel), "x");
            var fieldDic = typeof(ZTreportModel).GetProperties()
                .ToDictionary(x => x.Name.ToLower(), x => Expression.Lambda(Expression.Property(param, x), param));
            bool showCash = false, showGiftCardSales = false;
            var list = ReportMgr.ReportZT(this, fromdate, todate, type);
            
            total = list.Count;

            list.Action(x =>
            {
                if (x.Payments != null)
                    x.Payments.Where(z => z.Id != 0 && !z.Name.IsNullOrEmpty() && !dicPay.ContainsKey(z.Id))
                        .Action(z => { dicPay.Add(z.Id, z.Name); z.Vats.Action(w => { if (!dicVat.ContainsKey(w.Value)) dicVat.Add(w.Value, null); }); });

                showCash |= x.CashTransactionNumber != 0 || !x.ActualCashHoldingTotal.IsNullOrZero();
                showGiftCardSales |= !x.GiftCardSales.IsNullOrZero();
            });

            #region HiddenCols

            List<int> hidCashHoldColIdxs = new string[] { }
                .Select(x => fields.IndexOf(x)).ToList();
            var hiddenCols = new List<string>() {  };

            if (!showCash) hiddenCols.AddRange(new[] { "EmptyStrs[4]", "TotalIncCash", "ActualCashHoldingTotal" });
            if (!showGiftCardSales) hiddenCols.AddRange(new[] { "EmptyStrs[1]" });
            
            #endregion 

            #region Payments

            fields.AddRange(new[] { "TitlePayments", });

            var iBPay = fields.Count;
            var payIds = dicPay.OrderBy(x => x.Value).Select(x => x.Key).ToList();
            var vatIds = dicVat.Keys.OrderBy(x => x).ToList();
            list.Action(x =>
            {
                var lst = new List<ZTreportModel.PaymentModel>(dicPay.Count);
                for (var i = 0; i < payIds.Count; i++)
                {
                    var payId = payIds[i];
                    var d = x.Payments == null ? null : x.Payments.FirstOrDefault(z => z.Id == payId);
                    lst.Add(d = d ?? new ZTreportModel.PaymentModel()
                    {
                        Id = payId,
                        Name = dicPay[payId],
                        TotalExc = new OMoneyMc(),
                        TotalInc = new OMoneyMc(),
                        Vats = vatIds.Select(m => new ZTreportModel.VatModel() { Value = m, TotalVat = new OMoneyMc() }).ToList(),
                    });

                    var lst2 = new List<ZTreportModel.VatModel>(dicVat.Count);
                    for (var k = 0; k < vatIds.Count; k++)
                    {
                        var vatId = vatIds[k];
                        var d2 = d.Vats == null ? null : d.Vats.FirstOrDefault(z => z.Value == vatId);
                        lst2.Add(d2 = d2 ?? new ZTreportModel.VatModel() { Value = vatId, TotalVat = new OMoneyMc() });
                    }

                    d.Vats = lst2;
                }
                x.Payments = lst;

                var lst3 = new List<ZTreportModel.VatModel>(dicVat.Count);
                for (var k = 0; k < vatIds.Count; k++)
                {
                    var vatId = vatIds[k];
                    var d3 = x.CreditVats == null ? null : x.CreditVats.FirstOrDefault(z => z.Value == vatId);
                    lst3.Add(d3 = d3 ?? new ZTreportModel.VatModel() { Value = vatId, TotalVat = new OMoneyMc() });
                }
                x.CreditVats = lst3;
            });

            payIds.Action((o, i) => fields.Add(string.Format("Payments[{0}].Name", i)));

            fields.Add(string.Format("Payments[{0}].Name", payIds.Count));

            #endregion

            fields.AddRange(new[] { "EmptyStrs[4]", "EmptyStrs[8]", "GiftCardTxt", "GiftCardSalesNoReturn", "GiftCardSalesReturnAbs", "GiftCardSales", "EmptyStrs[5]", "CashTxt", "TotalIncCash", "CashTransactionNumber", "ActualCashHoldingTotal", "TotalTakeOutCash" ,"EmptyStrs[6]", "CreditTxt", "CreditCount", "CreditRow", "EmptyStrs[7]", "TotalTxt", "GrandTotalTxt" });
            
            #region List2

            var list2 = list
                .GroupBy(m => m.Date.IsNull() ? 0 : m.Date.Value.Value.ToFileTime(), (k, l) => l.OrderByDescending(z => z.RegisterId).ToList())
                .ToList(); 
            #endregion

            #region Sum

            DateTime dateMin = DateTime.MinValue, dateMax = DateTime.MinValue;
            if (list2.Count > 1)
            {
                var lstSum = new List<ZTreportModel>();
                list.GroupBy(m => string.Format("{0}-{1}", m.Type, m.RegisterId ?? 0)).OrderByDescending(m => m.Key).ToList().Action(gl =>
                {
                    dateMin = (DateTime)list[0].Date; dateMax = (DateTime)list[0].Date;
                    var props = typeof(ZTreportModel).GetProperties().Where(x => x.PropertyType.InList(typeof(int?), typeof(OMoney))).ToList();
                    var sum = new ZTreportModel()
                    {
                        Type = gl.First().Type,
                        RegisterId = gl.First().RegisterId,
                        Payments = dicPay.Select(m => new ZTreportModel.PaymentModel()
                        {
                            Id = m.Key,
                            Name = m.Value,
                            TotalExc = new OMoneyMc(),
                            TotalInc = new OMoneyMc(),
                            Vats = dicVat.Select(z => new ZTreportModel.VatModel() { Value = z.Key, TotalVat = new OMoneyMc() }).ToList()
                        }).ToList(),
                        CashTransactionNumber = 0,
                        TotalIncCash = 0,
                        TotalTakeOutCash = 0,
                        GiftCardSales = 0,
                        GiftCardSalesReturn = 0,
                        CreditCount = 0,
                        CreditTotalInc = 0,
                        CreditTotalExc = 0,
                        CreditVats = dicVat.Select(z => new ZTreportModel.VatModel() { Value = z.Key, TotalVat = new OMoneyMc() }).ToList(),
                        //TotalVats = dicVat.Select(z => new ZTreportModel.VatModel() { Value = z.Key, TotalVat = new OMoneyMc() }).ToList()
                    };

                    foreach (var itm in gl)
                    {
                        if (dateMin > itm.Date) dateMin = (DateTime)itm.Date;
                        if (dateMax < itm.Date) dateMax = (DateTime)itm.Date;
                        for (int k = 0; k < sum.Payments.Count; k++)
                        {
                            sum.Payments[k].TotalExc = (decimal)sum.Payments[k].TotalExc + (decimal)itm.Payments[k].TotalExc;
                            sum.Payments[k].TotalInc = (decimal)sum.Payments[k].TotalInc + (decimal)itm.Payments[k].TotalInc;
                            //sum.TotalExc = (decimal)sum.TotalExc + (decimal)itm.Payments[k].TotalExc;
                            //sum.TotalInc = (decimal)sum.TotalInc + (decimal)itm.Payments[k].TotalInc;

                            for (int k2 = 0; k2 < sum.Payments[k].Vats.Count; k2++)
                            {
                                sum.Payments[k].Vats[k2].TotalVat = (decimal)sum.Payments[k].Vats[k2].TotalVat + (decimal)itm.Payments[k].Vats[k2].TotalVat;
                                //sum.TotalVats[k2].TotalVat = (decimal)sum.TotalVats[k2].TotalVat + (decimal)itm.Payments[k].Vats[k2].TotalVat;
                            }
                        }

                        for (int k2 = 0; k2 < sum.CreditVats.Count; k2++)
                        {
                            sum.CreditVats[k2].TotalVat = (decimal)sum.CreditVats[k2].TotalVat + (decimal)itm.CreditVats[k2].TotalVat;
                        }

                        sum.CashTransactionNumber += itm.CashTransactionNumber;
                        sum.TotalIncCash = (decimal)sum.TotalIncCash + (decimal)itm.TotalIncCash;
                        sum.TotalTakeOutCash = (decimal)sum.TotalTakeOutCash + (decimal)itm.TotalTakeOutCash;
                        sum.GiftCardSales = (decimal)sum.GiftCardSales + (decimal)itm.GiftCardSales;
                        sum.GiftCardSalesReturn = (decimal)sum.GiftCardSalesReturn + (decimal)itm.GiftCardSalesReturn;
                        sum.CreditCount += itm.CreditCount;
                        sum.CreditTotalExc = (decimal)sum.CreditTotalExc + (decimal)itm.CreditTotalExc;
                        sum.CreditTotalInc = (decimal)sum.CreditTotalInc + (decimal)itm.CreditTotalInc;
                    }

                    sum.ActualCashHoldingTotal = 0; lstSum.Add(sum);
                });

                var first = lstSum.First();
                first.TotalGiftCardSales = list.Sum(z => z.GiftCardSales.Value ?? 0);
                first.TotalGiftCardSalesReturn = list.Sum(z => z.GiftCardSalesReturn.Value ?? 0);
                first.TotalCreditTotalInc = list.Sum(z => z.CreditTotalInc.Value ?? 0);
                first.TotalCreditTotalExc = list.Sum(z => z.CreditTotalExc.Value ?? 0);
                first.TotalPayments = list.SelectMany(z => z.Payments).GroupBy(z => z.Id, (k, lst) => new ZTreportModel.PaymentModel()
                {
                    Id = k, Name = dicPay[k],
                    TotalExc = lst.Sum(w => w.TotalExc.Value ?? 0),
                    TotalInc = lst.Sum(w => w.TotalInc.Value ?? 0)
                }).ToList();

                var card19 = first.TotalPayments.FirstOrDefault(m => m.Id == 19);
                if(card19 != null)
                {
                    var idx19 = first.TotalPayments.IndexOf(card19);
                    var lst19 = list.SelectMany(z => z.TerminalRecons).GroupBy(z => z.Name.ToUpper(), (k, lst) => new ZTreportModel.PaymentModel()
                    {
                        Name = "   " + k,
                        TotalInc = lst.Sum(w => w.Total)
                    }).OrderBy(m => m.Name).ToList();

                    lst19.Insert(0, new ZTreportModel.PaymentModel() { Name = "Herav".ModLocalize("Herav:") });

                    if (idx19 + 1 < first.TotalPayments.Count) first.TotalPayments.InsertRange(idx19 + 1, lst19);
                    else first.TotalPayments.AddRange(lst19);
                }

                first.TotalPaymentsGcSale = list.SelectMany(z => z.TerminalReconsGcSale).GroupBy(z => z.Name.ToUpper(), (k, lst) => new ZTreportModel.PaymentModel()
                {
                    Name = "   " + k,
                    TotalInc = lst.Sum(w => w.Total)
                }).OrderBy(m => m.Name).ToList();

                first.TotalPaymentsGcSale.Insert(0, new ZTreportModel.PaymentModel() { Name = "Herav".ModLocalize("Herav:") });

                list2.Add(lstSum);
            }

            #endregion

            #region Total
            list2.Where(m => m?.Count > 0).Action(m =>
            {
                var last = m.Last();
                var lstPay = m.SelectMany(z => z.Payments).ToList();
                last.TotalExc = lstPay.Sum(z => z.TotalExc.Value ?? 0);
                last.TotalInc = lstPay.Sum(z => z.TotalInc.Value ?? 0);
                last.TotalVats = lstPay.SelectMany(z => z.Vats).GroupBy(z => z.Value, (k, l) => new ZTreportModel.VatModel() { Value = k, TotalVat = l.Sum(z => z.TotalVat.Value ?? 0) }).ToList();
            });
            if (list2?.Count > 0 && list2.Last()?.Count > 0) 
                list2.Last().First().TotalInc2 = list2.Last().Last().TotalInc;
            #endregion

            #region PaySum
            list2.SelectMany(m => m).Action(m =>
            {
                m.Payments.Add(new ZTreportModel.PaymentModel()
                {
                    TotalExc = m.Payments.Sum(z => z.TotalExc.Value ?? 0),
                    TotalInc = m.Payments.Sum(z => z.TotalInc.Value ?? 0),
                    Vats = m.Payments.SelectMany(z => z.Vats).GroupBy(z => z.Value, (k, l) => new ZTreportModel.VatModel() { Value = k, TotalVat = l.Sum(w => w.TotalVat.Value ?? 0) }).ToList(),
                });
            });
            #endregion

            #region AddPay2Cols

            for (var i = 0; i <= payIds.Count; i++)
            {
                var exprIdx = typeof(ZTreportModel).ToExpression("Payments", i, param);
                fieldDic.Add(string.Format("Payments[{0}].Name", i).ToLower(),
                    Expression.Lambda(Expression.Property(exprIdx, "Name"), param));
            }

            #endregion

            for (var i = 0; i < new ZTreportModel().EmptyStrs.Length; i++)
                fieldDic.Add(string.Format("EmptyStrs[{0}]", i).ToLower(), Expression.Lambda(typeof(ZTreportModel).ToExpression("EmptyStrs", i, param), param));

            var hiddenColIdxs = hiddenCols.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var nonNums = new[]
            {
                "TitlePayments", "CashTxt", "GiftCardTxt", "RegisterTxt"
            }.Concat(fields.Where(m => m.StartsWith("Payments["))).Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var boldCols = new[]
            {
                "TitlePayments", "RegisterTxt", "CashTxt", "CreditTxt", "TotalTxt", "GrandTotalTxt"
            }.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);

            Action fSummary = null;
            const int topRows = 7;
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null, boldStyle = null, boldNumStyle = null, normHdrStyle = null, blankStyle = null;
            ToExcelR2S(list2, ref workbook, itm => itm.Id == 0 ? "SUM" : itm.Date.Text, fields.ToArray(), fieldDic, null,
                (workbk, sheet, cell, arrIdx, baseRwIdx) =>
                {
                    var topRows2 = arrIdx == 0 ? topRows : 0;
                    var rwIdx = cell.RowIndex - topRows2 - baseRwIdx;
                    #region BoldStyle
                    if (cell.ColumnIndex <= 1 && boldCols.ContainsKey(rwIdx))
                    {
                        if (boldStyle == null)
                        {
                            var fnt = workbk.CreateFont();
                            boldStyle = workbk.CreateCellStyle();
                            boldStyle.CloneStyleFrom(cell.CellStyle);
                            boldStyle.SetFont(fnt);
                            fnt.Boldweight = (short)FontBoldWeight.Bold;
                            //fnt.FontHeightInPoints += 1;
                        }
                        if (boldNumStyle == null)
                        {
                            boldNumStyle = workbk.CreateCellStyle();
                            boldNumStyle.CloneStyleFrom(boldStyle);
                            boldNumStyle.Alignment = HorizontalAlignment.Right;
                        }

                        if(cell.ColumnIndex == 0) cell.CellStyle = cell.ColumnIndex == 0 ? boldStyle : boldNumStyle;

                        //if (cell.ColumnIndex == 1 && !nonNums.ContainsKey(rwIdx)) 
                        //    cell.SetCellType(CellType.Numeric);

                        return;
                    }
                    #endregion

                    if (cell.ColumnIndex < 1 || nonNums.ContainsKey(rwIdx)) return; 

                    #region NumStyle
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.CloneStyleFrom(cell.CellStyle);
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                    #endregion
                },
                (wrkbook, sheet, itm, isHdr, rowNum, arrIdx, baseRwIdx, iArr) =>
                {
                    var topRows2 = arrIdx == 0 ? topRows : 0;
                    if (isHdr)
                    #region Hdr
                    {
                        if (topRows2 == 0) return 0;

                        for (int k = 0; k < topRows2; k++)
                        {
                            sheet.CreateRow(k);
                            sheet.AddMergedRegion(new CellRangeAddress(k, k, 0, 2));
                        }
                        sheet.GetRow(0).CreateCell(0).SetCellValue(settings.General.StoreName);
                        sheet.GetRow(1)
                            .CreateCell(0)
                            .SetCellValue(string.Format("{0}: {1}", StringTable.OrgNumber, settings.General.OrgNumber));
                        sheet.GetRow(2).CreateCell(0).SetCellValue(settings.General.Address);
                        sheet.GetRow(3).CreateCell(0).SetCellValue(DataService.GetCurrentSite().SiteUrl);
                        sheet.GetRow(4).CreateCell(0).SetCellValue(StringTable.ReportZt);
                        sheet.GetRow(5).CreateCell(0).SetCellValue("ID-nummer til kassepunkt".ModLocalize());
                        sheet.GetRow(6).CreateCell(0).SetCellValue(itm.Id == 0
                            ? string.Format("zt-report summarized date range".ModLocalize("Summarized report for {0} - {1}"), new ODateTime(dateMin), new ODateTime(dateMax))
                            : itm.Date.Text);

                        new[] { 0, 4, 5 }.Action(m =>
                        {
                            var cell = sheet.GetRow(m).Cells[0];
                            var fnt = wrkbook.CreateFont();
                            var boldStyle2 = wrkbook.CreateCellStyle();
                            boldStyle2.CloneStyleFrom(cell.CellStyle);
                            boldStyle2.SetFont(fnt);
                            fnt.Boldweight = (short)FontBoldWeight.Bold;
                            //fnt.FontHeightInPoints += 1;
                            cell.CellStyle = boldStyle2;
                        });
                    }
                    #endregion
                    else
                    {
                        foreach (var k in hiddenColIdxs.Keys) sheet.GetRow(k + topRows2 + baseRwIdx).ZeroHeight = true;

                        var rowReg = sheet.GetRow(1 + topRows2 + baseRwIdx);
                        rowReg.Cells[0].SetCellValue(rowReg.Cells[1].StringCellValue);
                        rowReg.RemoveCell(rowReg.Cells[1]);

                        #region PayHeader
                        var arrPayHdr = vatIds.Select(m => string.Format(itm.Payments[0].Vats[0].GetDisplayName(z => z.TotalVat), (double)(m * 100))).Concat(new[] { itm.Payments[0].GetDisplayName(m => m.TotalExc), itm.Payments[0].GetDisplayName(m => m.TotalInc) }).ToList();
                        var rwPayHdr = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx); 
                        for (var w = 0; w < arrPayHdr.Count; w++)
                        {
                            var cellStyle = normHdrStyle ?? (normHdrStyle = sheet.GetRow(iBPay + topRows2 + baseRwIdx).Cells[0].CellStyle);
                            if (1 + w >= rwPayHdr.Cells.Count)
                            {
                                rwPayHdr.CreateCell(1 + w); rwPayHdr.Cells[1 + w].SetCellType(rwPayHdr.Cells[0].CellType);
                            }
                            rwPayHdr.Cells[1 + w].CellStyle = cellStyle;
                            rwPayHdr.Cells[1 + w].SetCellValue(arrPayHdr[w]);
                        }
                        if (itm.RegisterId != null) rwPayHdr.Cells[0].SetCellValue("Kontant salg betalingsform".ModLocalize());
                        #endregion

                        #region PayRow
                        for (var k = 0; k < itm.Payments.Count; k++)
                        {
                            var zeroCount = 0;
                            var row = sheet.GetRow(iBPay + k + topRows2 + baseRwIdx);
                            var arrRw = itm.Payments[k].Vats.Select(m => m.TotalVat).Concat(new[] { itm.Payments[k].TotalExc, itm.Payments[k].TotalInc }).ToList();
                            row.Cells[0].SetCellValue(itm.Payments[k].Id == 0 ? itm.PayTotalTxt : dicPay[payIds[k]]);
                            for (var w = 0; w < arrRw.Count; w++)
                            {
                                if (1 + w >= row.Cells.Count)
                                {
                                    row.CreateCell(1 + w).CellStyle = row.Cells[1].CellStyle;
                                    row.Cells[1 + w].SetCellType(row.Cells[1].CellType);
                                }
                                row.Cells[1 + w].CellStyle = numStyle;
                                row.Cells[1 + w].SetCellValue(arrRw[w].IsNull() ? 0 : (double)arrRw[w].Value);
                                if (row.Cells[1 + w] == null || row.Cells[1 + w].NumericCellValue.Equals(0))
                                    zeroCount++;
                            }

                            if (zeroCount == arrRw.Count) row.ZeroHeight = true;
                        }
                        #endregion

                        #region GiftCard
                        if (itm.GiftCardSales.IsNullOrZero())
                        {
                            var rwGiftCardIdx = fields.IndexOf("GiftCardTxt");
                            for (var k = -1; k < 4; k++)
                                sheet.GetRow(rwGiftCardIdx + topRows2 + k + baseRwIdx).ZeroHeight = true;
                        }
                        #endregion

                        #region Cash
                        if (itm.CashTransactionNumber == 0)
                        {
                            var rwCashIdx = fields.IndexOf("CashTxt");
                            for (var k = -1; k < 5; k++)
                                sheet.GetRow(rwCashIdx + topRows2 + k + baseRwIdx).ZeroHeight = true;
                        }
                        else if (itm.Id == 0)
                            sheet.GetRow(fields.IndexOf("ActualCashHoldingTotal") + topRows2 + baseRwIdx).ZeroHeight = true;
                        #endregion

                        #region Credit  
                        var rwCreditIdx = fields.IndexOf("CreditCount");
                        var rwCredit = sheet.GetRow(rwCreditIdx + topRows2 + baseRwIdx - 1);
                        var rwCreditDat = sheet.GetRow(rwCreditIdx + topRows2 + baseRwIdx + 1);
                        rwCredit.RemoveCell(rwCredit.Cells[1]);
                        if (itm.CreditVats.Count != 0) 
                        {
                            var arrCreditHdr = vatIds.Select(m => string.Format(itm.CreditVats[0].GetDisplayName(z => z.TotalVat), (double)(m * 100))).Concat(new[] { itm.GetDisplayName(m => m.CreditTotalExc), itm.GetDisplayName(m => m.CreditTotalInc) }).ToList();
                            var arrCreditRw = itm.CreditVats.Select(m => m.TotalVat).Concat(new[] { itm.CreditTotalExc, itm.CreditTotalInc }).ToList();
                            for (var w = 0; w < arrCreditHdr.Count; w++)
                            {
                                var row = sheet.GetRow(rwCreditIdx + topRows2 + baseRwIdx);
                                var cellStyle = row.Cells[0].CellStyle;
                                if (1 + w >= row.Cells.Count)
                                {
                                    row.CreateCell(1 + w); row.Cells[1 + w].SetCellType(row.Cells[0].CellType);
                                }
                                if (1 + w >= rwCreditDat.Cells.Count)
                                {
                                    rwCreditDat.CreateCell(1 + w); rwCreditDat.Cells[1 + w].SetCellType(rwCreditDat.Cells[1].CellType);
                                }
                                row.Cells[1 + w].CellStyle = cellStyle;
                                row.Cells[1 + w].SetCellValue(arrCreditHdr[w]);
                                rwCreditDat.Cells[1 + w].SetCellValue((double)((decimal?)arrCreditRw[w] ?? 0));
                                rwCreditDat.Cells[1 + w].CellStyle = rwCreditDat.Cells[1].CellStyle;
                            }
                            rwCreditDat.Cells[0].SetCellValue(itm.CreditCount);
                            rwCreditDat.Cells[0].CellStyle = rwCreditDat.Cells[1].CellStyle;
                            rwCreditDat.Cells[0].SetCellType(CellType.Numeric);
                        }
                        if (itm.CreditCount == 0)
                        {
                            for (var k = -2; k < 2; k++)
                                sheet.GetRow(rwCreditIdx + topRows2 + k + baseRwIdx).ZeroHeight = true;
                        }
                        #endregion  
                        
                        #region Total  
                        var rwTotalIdx = fields.IndexOf("GrandTotalTxt");
                        var rwTotal = sheet.GetRow(rwTotalIdx + topRows2 + baseRwIdx - 1);
                        var rwTotalDat = sheet.GetRow(rwTotalIdx + topRows2 + baseRwIdx);
                        if (itm.TotalVats.SafeCount() != 0)
                        {
                            var arrTotalHdr = vatIds.Select(m => string.Format(itm.TotalVats[0].GetDisplayName(z => z.TotalVat), (double)(m * 100))).Concat(new[] { itm.GetDisplayName(m => m.TotalExc), itm.GetDisplayName(m => m.TotalInc) }).ToList();
                            var arrTotalRw = itm.TotalVats.Select(m => m.TotalVat).Concat(new[] { itm.TotalExc, itm.TotalInc }).ToList();
                            for (var w = 0; w < arrTotalHdr.Count; w++)
                            {
                                var row = rwTotal;
                                if (1 + w >= row.Cells.Count)
                                {
                                    row.CreateCell(1 + w); row.Cells[1 + w].SetCellType(row.Cells[0].CellType);
                                }
                                if (1 + w >= rwTotalDat.Cells.Count)
                                {
                                    rwTotalDat.CreateCell(1 + w); rwTotalDat.Cells[1 + w].SetCellType(rwTotalDat.Cells[1].CellType);
                                }
                                row.Cells[1 + w].CellStyle = normHdrStyle;
                                row.Cells[1 + w].SetCellValue(arrTotalHdr[w]);
                                rwTotalDat.Cells[1 + w].SetCellValue((double)((decimal?)arrTotalRw[w] ?? 0));
                                rwTotalDat.Cells[1 + w].CellStyle = numStyle;
                            }
                        }
                        else rwTotal.ZeroHeight = rwTotalDat.ZeroHeight = true;
                        #endregion

                        #region Summary
                        if (arrIdx == 0 && itm.TotalPayments.SafeCount() != 0 && fSummary == null) fSummary = () =>
                        {
                            int nMax = itm.TotalPayments.Count + 4 + itm.TotalPaymentsGcSale.Count, k = -1, k2 = -1;
                            var arrMap = new Dictionary<int, int>();
                            while (k < nMax)
                            {
                                var rw = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + k);
                                if (rw.ZeroHeight) nMax++;
                                else
                                {
                                    while (rw.Cells.Count < 6 + dicVat.Count) rw.CreateCell(rw.Cells.Count);
                                    rw.Cells[4 + dicVat.Count].CellStyle = normHdrStyle;
                                    rw.Cells[5 + dicVat.Count].CellStyle = numStyle;
                                    arrMap[k2++] = k;
                                }
                                k++;
                            }

                            var rwHdr = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[-1]);
                            while (rwHdr.Cells.Count < 6 + dicVat.Count) rwHdr.CreateCell(rwHdr.Cells.Count);
                            rwHdr.Cells[4 + dicVat.Count].SetCellValue(itm.TotalPaymentsTxt);
                            rwHdr.Cells[4 + dicVat.Count].CellStyle = boldStyle;
                            rwHdr.Cells[5 + dicVat.Count].CellStyle = boldStyle;
                            for (var w = 0; w < itm.TotalPayments.Count; w++)
                            {
                                var rw = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[w]);
                                while (rw.Cells.Count < 6 + dicVat.Count) rw.CreateCell(rw.Cells.Count);
                                rw.Cells[4 + dicVat.Count].SetCellValue(itm.TotalPayments[w].Name);
                                if (itm.TotalPayments[w].TotalInc.IsNull()) rw.Cells[5 + dicVat.Count].SetCellType(CellType.Blank);
                                else rw.Cells[5 + dicVat.Count].SetCellValue((double)(itm.TotalPayments[w].TotalInc.Value ?? 0));
                            }

                            var rwBottom = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[itm.TotalPayments.Count]);
                            rwBottom.Cells[4 + dicVat.Count].SetCellValue(itm.TotalIncTxt);
                            rwBottom.Cells[4 + dicVat.Count].CellStyle = boldStyle;
                            rwBottom.Cells[5 + dicVat.Count].SetCellValue((double)(itm.TotalInc2.Value ?? 0));
                            rwBottom.Cells[5 + dicVat.Count].CellStyle = boldNumStyle;

                            var rwBottom2 = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[itm.TotalPayments.Count + 1]);
                            rwBottom2.Cells[4 + dicVat.Count].SetCellValue(itm.GetDisplayName(z => z.TotalCreditTotalInc));
                            rwBottom2.Cells[5 + dicVat.Count].SetCellValue((double)(itm.TotalCreditTotalInc.Value ?? 0));

                            var rwBottom3 = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[itm.TotalPayments.Count + 2]);
                            rwBottom3.Cells[4 + dicVat.Count].SetCellValue(itm.GetDisplayName(z => z.TotalGiftCardSalesNoReturn));
                            rwBottom3.Cells[5 + dicVat.Count].SetCellValue((double)(itm.TotalGiftCardSalesNoReturn.Value ?? 0));

                            for (var w = 0; w < itm.TotalPaymentsGcSale.Count; w++)
                            {
                                var rw = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[itm.TotalPayments.Count + 3 + w]);
                                while (rw.Cells.Count < 6 + dicVat.Count) rw.CreateCell(rw.Cells.Count);
                                rw.Cells[4 + dicVat.Count].SetCellValue(itm.TotalPaymentsGcSale[w].Name);
                                if (itm.TotalPaymentsGcSale[w].TotalInc.IsNull()) rw.Cells[5 + dicVat.Count].SetCellType(CellType.Blank);
                                else rw.Cells[5 + dicVat.Count].SetCellValue((double)(itm.TotalPaymentsGcSale[w].TotalInc.Value ?? 0));
                            }

                            var rwBottom4 = sheet.GetRow(iBPay - 1 + topRows2 + baseRwIdx + arrMap[itm.TotalPayments.Count + 3 + itm.TotalPaymentsGcSale.Count]);
                            rwBottom4.Cells[4 + dicVat.Count].SetCellValue(itm.GetDisplayName(z => z.TotalGiftCardSalesReturn));
                            rwBottom4.Cells[5 + dicVat.Count].SetCellValue((double)Math.Abs(itm.TotalGiftCardSalesReturn.Value ?? 0));
                        };
                        if (arrIdx == iArr.Count - 1 && fSummary != null) 
                        {
                            fSummary(); fSummary = null;
                        }
                        #endregion
                    }
                    return isHdr ? topRows2 : 0;
                }, "EmptyStrs");

            using (var output = new MemoryStream())
            {
                if (workbook.NumberOfSheets == 0) workbook.CreateSheet();
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion

        #region ToExcelR2S

        /// <summary>one row to one sheet</summary>
        public static void ToExcelR2S<TModel>(List<List<TModel>> list, ref HSSFWorkbook workbook, Func<TModel, string> fSheetName, string[] fields,
            Dictionary<string, LambdaExpression> fieldDic = null, Func<PropertyInfo, string> fDispName = null,
            Action<HSSFWorkbook, ISheet, ICell, int, int> filter = null, Func<HSSFWorkbook, ISheet, TModel, bool, int, int, int, List<TModel>, int> fCustom = null, string breakField = null)
        {
            workbook = workbook ?? new HSSFWorkbook();

            var hdrfont = workbook.CreateFont();
            var hdrCss = workbook.CreateCellStyle();
            hdrCss.WrapText = true;
            hdrCss.VerticalAlignment = VerticalAlignment.Center;
            hdrCss.LeftBorderColor = hdrCss.TopBorderColor = hdrCss.RightBorderColor = hdrCss.BottomBorderColor = NPOI.HSSF.Util.HSSFColor.Grey25Percent.Index;
            hdrCss.BorderLeft = hdrCss.BorderRight = hdrCss.BorderTop = hdrCss.BorderBottom = BorderStyle.Thin;
            hdrCss.DataFormat = workbook.CreateDataFormat().GetFormat("Text");
            hdrCss.SetFont(hdrfont);
            if (fieldDic == null)
            {
                var param = Expression.Parameter(typeof(TModel), "x");
                fieldDic = fields.ToDictionary(x => x.ToLower(), x => Expression.Lambda(typeof(TModel).ToExpression(x, param), param));
            }

            if (fDispName == null) fDispName = x => x.GetDisplayName();

            fields = fields.Select(x => x.ToLower()).Where(x => fieldDic.ContainsKey(x)).ToArray();

            var colWidths = new int[fields.Length];
            var dataCss = workbook.CreateCellStyle();
            dataCss.WrapText = true;
            dataCss.VerticalAlignment = VerticalAlignment.Top;
            dataCss.LeftBorderColor = dataCss.TopBorderColor = dataCss.RightBorderColor = dataCss.BottomBorderColor = NPOI.HSSF.Util.HSSFColor.Grey25Percent.Index;
            dataCss.BorderLeft = dataCss.BorderRight = dataCss.BorderTop = dataCss.BorderBottom = BorderStyle.Thin;
            dataCss.DataFormat = workbook.CreateDataFormat().GetFormat("Text");
            var diExpCompiled = new Dictionary<string, Delegate>();
            foreach (var iArr in list)
            {
                int rowNumber = 0, maxColCount = 1;
                var sheet = fSheetName == null ? workbook.CreateSheet() : workbook.CreateSheet(fSheetName(iArr[0]));
                sheet.DisplayGridlines = false;

                for (var k = 0; k < iArr.Count; k++)
                {
                    var itm = iArr[k];
                    var baseSheetRwIdx = rowNumber;

                    if (fCustom != null && k == 0) rowNumber += fCustom(workbook, sheet, itm, true, rowNumber, k, baseSheetRwIdx, iArr);

                    var viewData = new ViewDataDictionary<TModel>(itm);

                    for (int i = 0; i < fields.Length; i++)
                    {
                        var row = sheet.CreateRow(rowNumber++);
                        if (breakField != null && fields[i].StartsWith(breakField, StringComparison.OrdinalIgnoreCase))
                        {
                            sheet.AddMergedRegion(new CellRangeAddress(row.RowNum, row.RowNum, 0, 1));
                            continue;
                        }

                        var exprHdr = fieldDic[fields[i]].Body as MemberExpression;
                        var headerName = exprHdr == null ? fields[i] : exprHdr.GetDisplayName(fDispName);
                        var cellHdr = row.CreateCell(0);
                        cellHdr.SetCellValue(headerName);
                        cellHdr.CellStyle = hdrCss;

                        var exprDat = fieldDic[fields[i]];
                        var cellDat = row.CreateCell(1);
                        cellDat.CellStyle = dataCss;
                        //row.CreateCell(2).CellStyle = cellDat.CellStyle = dataCss;

                        if (filter != null) { filter(workbook, sheet, cellHdr, k, baseSheetRwIdx); filter(workbook, sheet, cellDat, k, baseSheetRwIdx); }
                        
                        #region CellValue

                        var bodyExpr = exprDat.Body as MemberExpression;

                        if (bodyExpr != null && bodyExpr.Expression is ParameterExpression)
                        {
                            #region ParaExp
                            var metadata = ModelMetadata.FromStringExpression(ExpressionHelper.GetExpressionText(exprDat), viewData);
                            if (cellDat.CellType == CellType.Numeric)
                            {
                                if (metadata.Model != null) cellDat.SetCellValue(metadata.Model.ToExcelNumber());
                                else cellDat.SetCellType(CellType.Blank);
                            }
                            else
                            {
                                var sVal = (metadata.Model ?? "").ToString();
                                cellDat.SetCellValue(sVal);
                                if (!string.IsNullOrWhiteSpace(sVal))
                                {
                                    //sheet.AddMergedRegion(new CellRangeAddress(cellDat.RowIndex, cellDat.RowIndex, cellDat.ColumnIndex, cellDat.ColumnIndex + 1));
                                    //row.Height = (short)(2.2 * row.Height);
                                }
                            }
                            #endregion
                        }
                        else
                        {
                            Delegate oFunc;
                            if (!diExpCompiled.TryGetValue(fields[i], out oFunc)) diExpCompiled.Add(fields[i], oFunc = exprDat.Compile());
                            var cVal = oFunc.DynamicInvoke(itm);
                            if (cellDat.CellType == CellType.Numeric)
                            {
                                if (cVal != null) cellDat.SetCellValue(cVal.ToExcelNumber());
                                else cellDat.SetCellType(CellType.Blank);
                            }
                            else cellDat.SetCellValue((cVal ?? "").ToString());
                        } 
                        #endregion
                    }

                    if (fCustom != null) fCustom(workbook, sheet, itm, false, k == 0 ? rowNumber : 0, k/*arrIdx*/, baseSheetRwIdx/*baseRwIdx*/, iArr);

                    for (var i = sheet.FirstRowNum; i <= sheet.LastRowNum; i++)
                        maxColCount = Math.Max(maxColCount, sheet.GetRow(i).Cells.Count);
                }

                for (var i = 0; i < maxColCount; i++)
                {
                    var oldWidth = sheet.GetColumnWidth(i);
                    try { sheet.AutoSizeColumn(i); sheet.SetColumnWidth(i, sheet.GetColumnWidth(i) + 1 * 256); }
                    catch (Exception err) { sheet.SetColumnWidth(i, oldWidth); }
                }
            }

            if (list.Count >= 1000) System.Threading.Tasks.Task.Run(() => { System.Threading.Thread.Sleep(5000); GC.Collect(); });
        }

        #endregion


        #region ExportCposRefresh

        /// <summary>Copy from cpos.Export</summary>
        public ActionResult ExportCposRefresh(int? id, ODateTime fromdate, ODateTime todate)
        {
            int total;
            var fileName = "Zreport-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";

            #region fields
            var fields = new List<string>() {
                "TitleFromLastReport","TransactionNumber","WrongTransactionNumber","RebatedTransactionNumber",
                "GiftcardTransactionNumber","FakturaTransactionNumber", "CreditcardTransactionNumber", "CashTransactionNumber",
                "SplitTransactionNumber", "SellGiftcardTransactionNumber", "OfflineTransactionNumber",
                "EmptyStrs[0]","TitleTotalSales","TotalExc","TotalVAT","TotalInc",
                "EmptyStrs[1]","TitlePaymentGiftcard","TotalExcGiftcard","TotalVATGiftcard","TotalIncGiftcard",
                "EmptyStrs[2]", "TitlePaymentFaktura","TotalExcFaktura","TotalVATFaktura","TotalIncFaktura",
                "EmptyStrs[3]","TitlePaymentCreditcard","TotalExcCreditcard", "TotalVATCreditcard","TotalIncCreditcard",
                "EmptyStrs[4]","TitlePaymentCash","StartCashHolding","TotalExcCash","TotalVATCash","TotalIncCash","ExpectedCashHoldingTotal",
                "ActualCashHoldingTotal",
                "TotalAddedCash","AddedCashNumber","TotalTakeOutCash","TakeOutCashNumber","OpenCashDrawerNumber","EndTakeOutTotal",
                "NextStartCashHolding","CashHoldingNote","TotalRoundingUp",
                "TotalRemit", "RemitTransactionNumber","TotalPaidByRemit","TransactionPaidByRemit","TotalSellGiftcard",
                //"CashSlipInfo", "TotalCashSale","TotalCashPetty","TotalCashSlip",    
                "EmptyStrs[6]","TitleVats",
            };
            #endregion

            var dicCate = new Dictionary<int, string>();
            var dicVat = new Dictionary<decimal, string>();
            var typeD = Type.GetType("Claw.Modules.Eshop.Cpos.Domain.Zreport,Claw.Modules.Eshop.Cpos");
            var typeM = Type.GetType("Claw.Modules.Eshop.Models.ZreportModel,Claw.Modules.Eshop.Cpos");
            var typeMCat = Type.GetType("Claw.Modules.Eshop.Models.ZreportCategoryModel,Claw.Modules.Eshop.Cpos");
            var typeMVat = Type.GetType("Claw.Modules.Eshop.Models.ZreportVatModel,Claw.Modules.Eshop.Cpos");
            var reportMgr = Type.GetType("Claw.Modules.Eshop.Cpos.DAL.ReportMgr,Claw.Modules.Eshop.Cpos");
            var obj = DataService.GetObject(typeD, id ?? 0);
            var registryId = obj.SafeInvokeProperty<int>("CashRegisterNumber");
            var date = obj.SafeInvokeProperty<DateTime>("CreatedDate");
            var hSql = string.Format(@"select ord.Id 
            from {0} as ord 
            where ord.CashRegisterNumber = {1} and ord.ZReport = 1
            and ord.CreatedDate >= '{2:yyyy-MM-dd}' and ord.CreatedDate < '{3:yyyy-MM-dd}' ", typeof(Eshop.Domain.Order).FullName, registryId, date, date.AddDays(1).Date);

            var ids = BaseMgr.GetList<int>(this, hSql).ToArray();
            var param = Expression.Parameter(typeM, "x");
            var fieldDic = typeM.GetProperties()
                .ToDictionary(x => x.Name.ToLower(), x => Expression.Lambda(Expression.Property(param, x), param));
            bool showCashHolding = false, showRemit = false, showRecon = false, showCash = false, showCreditcard = false, showGiftcard = false, showFaktura = false;
            //Generate(IDB db, Claw.Core.Domain.User user, int registryId, DateTime? date, string reconTransaction,
            //string reconSum, string reconInfo, int[] ids = null, bool testData = false, bool xreport = false)
            var user = DataService.GetObject<Claw.Core.Domain.User>(0, "Username", "webmaster");
            var rpt = reportMgr.GetMethod("Generate").Invoke(null, new object[] { this, user, registryId, null, "", "", "", ids, false, false });
            var rptM = Mapper.Map(rpt, typeD, typeM);
            var list = new[] { rptM }.ToList().Action(x =>
            {
                var categories = x.SafeInvokeProperty<IList>("Categories");
                if (categories != null)
                    categories.Cast<object>()
                    .Select(z => new { CategoryId = z.SafeInvokeProperty<int?>("CategoryId"), CategoryName = z.SafeInvokeProperty<string>("CategoryName") })
                    .Where(z => z.CategoryId != 0 && !z.CategoryName.IsNullOrEmpty() && !dicCate.ContainsKey(z.CategoryId ?? 0))
                        .Action(z => dicCate.Add(z.CategoryId ?? 0, z.CategoryName));

                var vats = x.SafeInvokeProperty<IList>("Vats");
                if (vats != null)
                    vats.Cast<object>()
                    .Select(z => new { Vat = z.SafeInvokeProperty<OFloat>("Vat"), VatName = z.SafeInvokeProperty<string>("VatName") })
                    .Where(z => z.Vat != null && !dicVat.ContainsKey((decimal)z.Vat.Value))
                        .Action(z => dicVat.Add((decimal)z.Vat.Value, z.VatName));

                showCashHolding |= x.SafeInvokeProperty<bool>("ShowCashHolding"); 
                showRemit |= x.SafeInvokeProperty<bool>("ShowRemit"); 
                showRecon |= x.SafeInvokeProperty<bool>("ShowRecon"); 
                showCash |= x.SafeInvokeProperty<bool>("ShowCash");
                showCreditcard |= x.SafeInvokeProperty<bool>("ShowCreditcard"); 
                showGiftcard |= x.SafeInvokeProperty<bool>("ShowGiftcard"); 
                showFaktura |= x.SafeInvokeProperty<bool>("ShowFaktura");
            });

            #region HiddenCols

            List<int> hidCashHoldColIdxs = new[] { "StartCashHolding", "ExpectedCashHoldingTotal", "ActualCashHoldingTotal", "CashHoldingNote" }
                .Select(x => fields.IndexOf(x)).ToList();
            var hiddenCols = new List<string>() { "OfflineTransactionNumber", };

            if (!showCashHolding) hiddenCols.AddRange(new[] { "StartCashHolding", "ExpectedCashHoldingTotal", "ActualCashHoldingTotal", "CashHoldingNote" });
            if (!showRemit) hiddenCols.AddRange(new[] { "TotalRemit", "RemitTransactionNumber", "TotalPaidByRemit", "TransactionPaidByRemit" });
            //if (!showRecon) hiddenCols.AddRange(new[] {"EmptyStrs[5]", "ReconTransaction", "ReconSum", "ReconInfo" });
            if (!showCash) hiddenCols.AddRange(new[] { "EmptyStrs[4]", "TitlePaymentCash", "TotalExcCash", "TotalVATCash", "TotalIncCash" });
            if (!showCreditcard) hiddenCols.AddRange(new[] { "EmptyStrs[3]", "TitlePaymentCreditcard", "TotalExcCreditcard", "TotalVATCreditcard", "TotalIncCreditcard" });
            if (!showGiftcard) hiddenCols.AddRange(new[] { "EmptyStrs[1]", "TitlePaymentGiftcard", "TotalExcGiftcard", "TotalVATGiftcard", "TotalIncGiftcard" });
            if (!showFaktura) hiddenCols.AddRange(new[] { "EmptyStrs[2]", "TitlePaymentFaktura", "TotalExcFaktura", "TotalVATFaktura", "TotalIncFaktura" });

            #endregion 

            #region Vats

            var iBVat = fields.Count;
            var vatIds = dicVat.OrderBy(x => x.Value).Select(x => x.Key).ToList();
            list.Action(x =>
            {
                var lst = (IList)Activator.CreateInstance(typeM.GetProperty("Vats").PropertyType);
                for (var i = 0; i < vatIds.Count; i++)
                {
                    var vatId = vatIds[i];
                    var vats = x.SafeInvokeProperty<IList>("Vats");
                    var d = vats == null ? null : vats.Cast<object>().FirstOrDefault(z => z.SafeInvokeProperty<OFloat>("Vat") == vatId);
                    if (d == null)
                    {
                        d = Activator.CreateInstance(typeMVat);
                        d.SafeInvokeProperty("Vat", vatId);
                        d.SafeInvokeProperty("TotalVAT", new OMoney());
                        d.SafeInvokeProperty("TotalInc", new OMoney());
                    }
                    lst.Add(d);
                }
                x.SafeInvokeProperty("Vats", lst);
            });

            vatIds.Action((o, i) =>
            {
                fields.Add(string.Format("Vats[{0}].TotalExc.Value", i));
                fields.Add(string.Format("Vats[{0}].TotalVAT.Value", i));
                fields.Add(string.Format("Vats[{0}].TotalInc.Value", i));
            });

            #endregion

            #region AddVat2Cols

            for (var i = 0; i < vatIds.Count; i++)
            {
                var exprIdx = typeM.ToExpression("Vats", i, param);
                fieldDic.Add(string.Format("Vats[{0}].TotalExc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalExc"), "Value"), param));
                fieldDic.Add(string.Format("Vats[{0}].TotalVAT.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalVAT"), "Value"), param));
                fieldDic.Add(string.Format("Vats[{0}].TotalInc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalInc"), "Value"), param));
            }

            #endregion

            #region Categories

            fields.AddRange(new[] { "EmptyStrs[7]", "TitleCategories", });

            var iBCate = fields.Count;
            var cateIds = dicCate.OrderBy(x => x.Value).Select(x => x.Key).ToList();
            list.Action(x =>
            {
                var lst = (IList)Activator.CreateInstance(typeM.GetProperty("Categories").PropertyType);
                for (var i = 0; i < cateIds.Count; i++)
                {
                    var cateId = cateIds[i];
                    var categories = x.SafeInvokeProperty<IList>("Categories");
                    var d = categories == null ? null : categories.Cast<object>().FirstOrDefault(z => z.SafeInvokeProperty<int?>("CategoryId") == cateId);
                    if (d == null)
                    {
                        d = Activator.CreateInstance(typeMCat);
                        d.SafeInvokeProperty("CategoryId", cateId);
                        d.SafeInvokeProperty("CategoryName", dicCate[cateId]);
                        d.SafeInvokeProperty("TotalVAT", new OMoney());
                        d.SafeInvokeProperty("TotalInc", new OMoney());
                    }
                    lst.Add(d);
                };
                x.SafeInvokeProperty("Categories", lst);
            });

            cateIds.Action((o, i) =>
            {
                fields.Add(string.Format("Categories[{0}].TotalExc.Value", i));
                fields.Add(string.Format("Categories[{0}].TotalVAT.Value", i));
                fields.Add(string.Format("Categories[{0}].TotalInc.Value", i));
            });

            #endregion

            #region AddCate2Cols

            for (var i = 0; i < cateIds.Count; i++)
            {
                var exprIdx = typeM.ToExpression("Categories", i, param);
                fieldDic.Add(string.Format("Categories[{0}].TotalExc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalExc"), "Value"), param));
                fieldDic.Add(string.Format("Categories[{0}].TotalVAT.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalVAT"), "Value"), param));
                fieldDic.Add(string.Format("Categories[{0}].TotalInc.Value", i).ToLower(),
                    Expression.Lambda(Expression.Property(Expression.Property(exprIdx, "TotalInc"), "Value"), param));
            }

            #endregion

            #region SUM

            DateTime dateMin = DateTime.MinValue, dateMax = DateTime.MinValue;
            if (list.Count > 1)
            {
                dateMin = (DateTime)list[0].SafeInvokeProperty<ODateTime>("ReportDate"); dateMax = (DateTime)list[0].SafeInvokeProperty<ODateTime>("ReportDate");
                var props = typeM.GetProperties()
                    .Where(x => x.PropertyType.InList(typeof(int?), typeof(OMoney)))
                    .ToList();
                var sum = Activator.CreateInstance(typeM);
                var categories = (IList)Activator.CreateInstance(typeM.GetProperty("Categories").PropertyType);
                var vats = (IList)Activator.CreateInstance(typeM.GetProperty("Vats").PropertyType);
                sum.SafeInvokeProperty("Categories", categories);
                sum.SafeInvokeProperty("Vats", vats);

                list[0].SafeInvokeProperty<IList>("Categories").Cast<object>().Action(x =>
                {
                    var d = Activator.CreateInstance(typeMCat);
                    d.SafeInvokeProperty("CategoryId", x.SafeInvokeProperty<int?>("CategoryId"));
                    d.SafeInvokeProperty("CategoryName", x.SafeInvokeProperty<string>("CategoryName"));
                    d.SafeInvokeProperty("TotalVAT", new OMoney(0));
                    d.SafeInvokeProperty("TotalInc", new OMoney(0));
                    categories.Add(d);
                });

                list[0].SafeInvokeProperty<IList>("Vats").Cast<object>().Action(x =>
                {
                    var d = Activator.CreateInstance(typeMVat);
                    d.SafeInvokeProperty("Vat", x.SafeInvokeProperty<OFloat>("Vat"));
                    d.SafeInvokeProperty("TotalVAT", new OMoney(0));
                    d.SafeInvokeProperty("TotalInc", new OMoney(0));
                    vats.Add(d);
                });

                Func<Type, object, object, object> fPlus = (type, a, b) =>
                {
                    if (a == null || b == null) return a ?? b;

                    if (type == typeof(int?)) return (int?)a + (int?)b;
                    else return new OMoney((decimal)(OMoney)a + (decimal)(OMoney)b);
                };

                foreach (var itm in list)
                {
                    var itmCategories = itm.SafeInvokeProperty<IList>("Categories");
                    var itmVats = itm.SafeInvokeProperty<IList>("Vats");
                    if (dateMin > itm.SafeInvokeProperty<ODateTime>("ReportDate")) dateMin = (DateTime)itm.SafeInvokeProperty<ODateTime>("ReportDate");
                    if (dateMax < itm.SafeInvokeProperty<ODateTime>("ReportDate")) dateMax = (DateTime)itm.SafeInvokeProperty<ODateTime>("ReportDate");
                    foreach (var prop in props.Where(m => m.CanWrite))
                        prop.SetValue(sum, fPlus(prop.PropertyType, prop.GetValue(sum), prop.GetValue(itm)));
                    for (int k = 0; k < categories.Count; k++)
                    {
                        categories[k].SafeInvokeProperty("TotalVAT", categories[k].SafeInvokeProperty<decimal>("TotalVAT") + itmCategories[k].SafeInvokeProperty<decimal>("TotalVAT"));
                        categories[k].SafeInvokeProperty("TotalInc", categories[k].SafeInvokeProperty<decimal>("TotalInc") + itmCategories[k].SafeInvokeProperty<decimal>("TotalInc"));
                    }
                    for (int k = 0; k < vats.Count; k++)
                    {
                        vats[k].SafeInvokeProperty("TotalVAT", vats[k].SafeInvokeProperty<decimal>("TotalVAT") + itmVats[k].SafeInvokeProperty<decimal>("TotalVAT"));
                        vats[k].SafeInvokeProperty("TotalInc", vats[k].SafeInvokeProperty<decimal>("TotalInc") + itmVats[k].SafeInvokeProperty<decimal>("TotalInc"));
                    }
                }

                sum.SafeInvokeProperty("OrgNum", list[0].SafeInvokeProperty<string>("OrgNum"));
                sum.SafeInvokeProperty("ShopWeb", list[0].SafeInvokeProperty<string>("ShopWeb"));
                sum.SafeInvokeProperty("ShopName", list[0].SafeInvokeProperty<string>("ShopName"));
                sum.SafeInvokeProperty("ShopAddress", list[0].SafeInvokeProperty<string>("ShopAddress"));
                sum.SafeInvokeProperty("CashRegisterNumber", list[0].SafeInvokeProperty<int?>("CashRegisterNumber"));
                sum.SafeInvokeProperty("StartCashHolding", 0);
                sum.SafeInvokeProperty("ExpectedCashHoldingTotal", 0);
                sum.SafeInvokeProperty("ActualCashHoldingTotal", 0);

                list.Add(sum);
            }

            #endregion

            var reconFields = new[] { "EmptyStrs[5]", "TitleRecon", "ReconTransaction", "ReconSum", "ReconInfo" };
            fields.AddRange(reconFields);
            var reconFieldIdx = reconFields.Select(x => fields.IndexOf(x)).ToArray();
            var instM = Activator.CreateInstance(typeM);

            for (var i = 0; i < instM.SafeInvokeProperty<string[]>("EmptyStrs").Length; i++)
                fieldDic.Add(string.Format("EmptyStrs[{0}]", i).ToLower(), Expression.Lambda(typeM.ToExpression("EmptyStrs", i, param), param));

            var hiddenColIdxs = hiddenCols.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var nonNums = new[]
            {
                "ReconInfo", "ReconTransaction", "ReconSum", "CashSlipInfo", "CashHoldingNote",
                "TitleFromLastReport", "TitleTotalSales",  "TitlePaymentFaktura","TitlePaymentGiftcard","TitlePaymentCreditcard" ,"TitlePaymentCash" ,
                "TitleCategories", "TitleRecon", "TitleVats",
            }.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);
            var boldCols = new[]
            {
                "TitleFromLastReport", "TitleTotalSales",  "TitlePaymentFaktura", "TitlePaymentGiftcard", "TitlePaymentCreditcard", "TitlePaymentCash", "TitleVats", "TitleCategories",
                "TotalInc", "TotalIncCreditcard", "TotalIncGiftcard", "TotalIncFaktura", "TotalIncCash", "TotalRoundingUp", "TitleRecon",
            }.Select(x => fields.IndexOf(x)).ToDictionary(x => x, x => x);

            const int topRows = 7;
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null, boldStyle = null, boldNumStyle = null;
            ExportHelper.ToExcelR2S(list, ref workbook, itm => itm.SafeInvokeProperty<int>("Id") == 0 ? "SUM" : string.Format("{0} - {1}", itm.SafeInvokeProperty<ODateTime>("ReportDate"), itm.SafeInvokeProperty<int>("ReportId")), fields.ToArray(), fieldDic, null,
                (workbk, sheet, cell) =>
                {
                    #region BoldStyle
                    if (cell.ColumnIndex <= 1 && boldCols.ContainsKey(cell.RowIndex - topRows))
                    {
                        if (boldStyle == null)
                        {
                            var fnt = workbk.CreateFont();
                            boldStyle = workbk.CreateCellStyle();
                            boldStyle.CloneStyleFrom(cell.CellStyle);
                            boldStyle.SetFont(fnt);
                            fnt.Boldweight = (short)FontBoldWeight.Bold;
                            fnt.FontHeightInPoints += 1;
                        }
                        if (boldNumStyle == null)
                        {
                            boldNumStyle = workbk.CreateCellStyle();
                            boldNumStyle.CloneStyleFrom(boldStyle);
                            boldNumStyle.Alignment = HorizontalAlignment.Right;
                        }
                        cell.CellStyle = cell.ColumnIndex == 0 ? boldStyle : boldNumStyle;
                        if (cell.ColumnIndex == 1 && !nonNums.ContainsKey(cell.RowIndex - topRows)) cell.SetCellType(CellType.Numeric);
                        return;
                    }
                    #endregion

                    if (cell.ColumnIndex < 1 || nonNums.ContainsKey(cell.RowIndex - topRows)) return;

                    #region NumStyle
                    if (numStyle == null)
                    {
                        numStyle = workbk.CreateCellStyle();
                        numStyle.CloneStyleFrom(cell.CellStyle);
                        numStyle.Alignment = HorizontalAlignment.Right;
                    }
                    cell.CellStyle = numStyle;
                    cell.SetCellType(CellType.Numeric);
                    #endregion
                },
                (wrkbook, sheet, itm, isHdr, rowNum) =>
                {
                    if (isHdr)
                    {
                        for (int k = 0; k < topRows; k++)
                        {
                            sheet.CreateRow(k);
                            sheet.AddMergedRegion(new CellRangeAddress(k, k, 0, 1));
                        }
                        sheet.GetRow(0).CreateCell(0).SetCellValue(itm.SafeInvokeProperty<string>("ShopName"));
                        sheet.GetRow(1)
                            .CreateCell(0)
                            .SetCellValue(string.Format("{0}: {1}", "OrgNum", itm.SafeInvokeProperty<string>("OrgNum")));
                        sheet.GetRow(2).CreateCell(0).SetCellValue(itm.SafeInvokeProperty<string>("ShopAddress"));
                        sheet.GetRow(3).CreateCell(0).SetCellValue(itm.SafeInvokeProperty<string>("ShopWeb"));
                        sheet.GetRow(4).CreateCell(0).SetCellValue(itm.SafeInvokeProperty<string>("ReportBy"));
                        sheet.GetRow(5).CreateCell(0).SetCellValue(itm.SafeInvokeProperty<int>("Id") == 0
                            ? string.Format(
                                "zreport summarized date range".ModLocalize("Summarized report for {0} - {1}"),
                                new ODateTime(dateMin), new ODateTime(dateMax))
                            : string.Format("{0}: {1}, {2}", "ReportId", itm.SafeInvokeProperty<int>("Id"),
                                itm.SafeInvokeProperty<ODateTime>("ReportDate").TextF));
                    }
                    else
                    {
                        foreach (var k in (itm.SafeInvokeProperty<bool>("ShowRecon")
                            ? (itm.SafeInvokeProperty<string>("ReconInfo").IsNullOrEmpty() ? new[] { reconFieldIdx[4] } : new[] { reconFieldIdx[2], reconFieldIdx[3] }) : reconFieldIdx))
                            sheet.GetRow(k + topRows).ZeroHeight = true;

                        if (!itm.SafeInvokeProperty<string>("ReconInfo").IsNullOrEmpty())
                        {
                            var rw = sheet.GetRow(reconFieldIdx[4] + topRows);
                            sheet.AddMergedRegion(new CellRangeAddress(rw.RowNum, rw.RowNum, 0, 2));
                            rw.GetCell(1).SetCellValue("");
                            rw.GetCell(0).SetCellValue("\r\n" + itm.SafeInvokeProperty<string>("ReconInfo"));
                            rw.Height *= (short)(itm.SafeInvokeProperty<string>("ReconInfo").Split(new[] { '\n' }).Length * 0.45 + 1);

                            var style = wrkbook.CreateCellStyle();
                            style.CloneStyleFrom(rw.GetCell(0).CellStyle);
                            style.VerticalAlignment = VerticalAlignment.Top;
                            style.Indention = 1;
                            rw.GetCell(0).CellStyle = style;
                        }

                        foreach (var k in hiddenColIdxs.Keys) sheet.GetRow(k + topRows).ZeroHeight = true;

                        if (itm.SafeInvokeProperty<bool>("ShowCashHolding"))
                        {
                            if (itm.SafeInvokeProperty<string>("CashHoldingNote").IsNullOrEmpty()) sheet.GetRow(hidCashHoldColIdxs.Last() + topRows).ZeroHeight = true;
                        }
                        else foreach (var k in hidCashHoldColIdxs) sheet.GetRow(k + topRows).ZeroHeight = true;

                        for (var k = 0; k < vatIds.Count; k++)
                        {
                            var zeroCount = 0;
                            for (var w = 0; w < 3; w++)
                            {
                                var cells = sheet.GetRow(iBVat + k * 3 + w + topRows).Cells;
                                cells[0].SetCellValue(string.Format("{0} ({1})", dicVat[vatIds[k]], cells[0].StringCellValue));
                                if (cells[1] == null || cells[1].NumericCellValue.Equals(0))
                                    zeroCount++;
                            }

                            if (zeroCount == 3)
                                for (var w = 0; w < 3; w++) sheet.GetRow(iBVat + k * 3 + w + topRows).ZeroHeight = true;
                        }

                        for (var k = 0; k < cateIds.Count; k++)
                        {
                            var zeroCount = 0;
                            for (var w = 0; w < 3; w++)
                            {
                                var cells = sheet.GetRow(iBCate + k * 3 + w + topRows).Cells;
                                cells[0].SetCellValue(string.Format("{0} ({1})", dicCate[cateIds[k]], cells[0].StringCellValue));
                                if (cells[1] == null || cells[1].NumericCellValue.Equals(0))
                                    zeroCount++;
                            }

                            if (zeroCount == 3)
                                for (var w = 0; w < 3; w++) sheet.GetRow(iBCate + k * 3 + w + topRows).ZeroHeight = true;
                        }
                    }
                    return isHdr ? topRows : 0;
                }, "EmptyStrs");

            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return File(output.ToArray(), "application/vnd.ms-excel", fileName);
            }
        }

        #endregion
    }
}