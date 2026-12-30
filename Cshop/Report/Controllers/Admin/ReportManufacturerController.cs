using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Claw.Modules.Eshop.Product.DAL;
using Kendo.Mvc.UI;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportManufacturerController : BaseController
    {
        public ReportManufacturerController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ReportManufacturerModel.SearchModel searchInfo)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.SearchInfo = searchInfo ?? new ReportManufacturerModel.SearchModel();
            ViewBag.Manufacturers = ManufacturerMgr.GetAll(this, 0);
            ViewBag.Suppliers = SupplierMgr.GetAll(this);
            ViewBag.CustGroups = CustGroupMgr.GetAll(this);
            ViewBag.CashRegisters = (ReportMgr.FuncCashRegister == null ? null : ReportMgr.FuncCashRegister(this)) ?? new List<System.Tuple<int, string>>();
            ViewBag.Users = DataService.GetAll<Claw.Core.Domain.User>()
                .Where(m => m.Usercms_UserRoleses.Cast<Claw.Core.Domain.UserRole>().Count(z => !z.Role.RoleName.InList("Anonymous", "Register")) > 0)
                .ToList();

            return ClawView("Admin/ReportManufacturersIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportManufacturerModel.SearchModel searchInfo)
        {
            TrimReq(request);

            string sortField = "Quantity";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(searchInfo, sortField, sortDir);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        List<ReportManufacturerModel> ListRaw(ReportManufacturerModel.SearchModel searchInfo, string sortField = "Quantity", SortDirection sortDir = SortDirection.Descending)
        {
            var items = ReportMgr.ReportManufacturer(this, searchInfo.FromDate, searchInfo.ToDate, searchInfo.ManufacturerIds, searchInfo.SupplierIds,
                    null, searchInfo.CategoryIds, searchInfo.CustGroupId, searchInfo.CashRegisterId, searchInfo.UserId,
                    searchInfo.Type == 0 ? (byte?)null : searchInfo.Type)
                .Select(x => new ReportManufacturerModel()
                {
                    Id = (int)x.Key,
                    Name = ((Manufacturer)x.Manufacturer).GetName(),
                    Quantity = ((object)x.SumQty).SafeChangeType<int?>() ?? 0,
                    Orders = ((object)x.Orders).SafeChangeType<int?>() ?? 0,
                    TotalSalesInc = (((object)x.TotalSalesInc).SafeChangeType<decimal?>() - ((object)x.TotalDiscountInc).SafeChangeType<decimal?>()).ToOMoney(true),
                    TotalSalesExc = (((object)x.TotalSalesExc).SafeChangeType<decimal?>() - ((object)x.TotalDiscountExc).SafeChangeType<decimal?>()).ToOMoney(true),
                    TotalCostExc = ((object)x.TotalCostExc).SafeChangeType<decimal?>().ToOMoney(true),
                    IncomeRatio = new OFloat(Math.Round(x.IncomeRatio, 2)),
                    TotalDiscountExc = ((object)x.TotalDiscountExc).SafeChangeType<decimal?>().ToOMoney(true),
                    TotalDiscountInc = ((object)x.TotalDiscountInc).SafeChangeType<decimal?>().ToOMoney(true),
                }).ToList();

            #region Sorting

            var sum = items.Count > 1 ? items.Last() : null;
            if (sum != null) items.RemoveAt(items.Count - 1);

            var asc = sortDir == SortDirection.Ascending;
            switch (sortField)
            {
                case "Name":
                    items = (asc ? items.OrderBy(x => x.Name) : items.OrderByDescending(x => x.Name)).ToList();
                    break;
                case "Quantity":
                    items = (asc ? items.OrderBy(x => x.Quantity) : items.OrderByDescending(x => x.Quantity)).ToList();
                    break;
                case "Orders":
                    items = (asc ? items.OrderBy(x => x.Orders) : items.OrderByDescending(x => x.Orders)).ToList();
                    break;
                case "TotalCostExc":
                    items = (asc ? items.OrderBy(x => x.TotalCostExc) : items.OrderByDescending(x => x.TotalCostExc)).ToList();
                    break;
                case "TotalSalesInc":
                    items = (asc ? items.OrderBy(x => x.TotalSalesInc) : items.OrderByDescending(x => x.TotalSalesInc)).ToList();
                    break;
                case "GrossProfit":
                    items = (asc ? items.OrderBy(x => x.GrossProfit) : items.OrderByDescending(x => x.GrossProfit)).ToList();
                    break;
                case "GrossProfitRatio":
                    items = (asc ? items.OrderBy(x => x.GrossProfitRatio) : items.OrderByDescending(x => x.GrossProfitRatio)).ToList();
                    break;
                case "IncomeRatio":
                    items = (asc ? items.OrderBy(x => x.IncomeRatio) : items.OrderByDescending(x => x.IncomeRatio)).ToList();
                    break;
            }

            if (sum != null) items.Add(sum);

            #endregion

            return items;
        }

        #endregion

        #region Export

        public ActionResult Export(ReportManufacturerModel.SearchModel searchInfo)
        {
            var fileName = "Totalrapport-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var list = ListRaw(searchInfo);
            var sumInfo = list.FirstOrDefault(m => m.Id == 0);
            var actParams = searchInfo.GetActiveParams(this);

            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            ExportHelper.ToExcel(list.Where(m => m.Id != 0).ToList(), ref workbook, string.Format("{0} - {1}", searchInfo.FromDate, searchInfo.ToDate ?? new ODateTime(DateTime.Now)), list.SafeCount() < 500,
                new[] { "Name", "IncomeRatio.Value", "TotalSalesInc.Value", "TotalSalesExc.Value", "TotalCostExc.Value", "GrossProfit.Value", "GrossProfitRatio.Value", "Quantity", "Orders" },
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
                }, actParams.Count + 1, 1, (workbk, sheet, topRws, bottomRws) =>
                {
                    var font = workbk.CreateFont();
                    var style = workbk.CreateCellStyle();
                    style.CloneStyleFrom(bottomRws[0].Cells[0].CellStyle);
                    style.BorderLeft = style.BorderRight = style.BorderTop = style.BorderBottom = NPOI.SS.UserModel.BorderStyle.Thin;
                    style.Alignment = HorizontalAlignment.Right;
                    font.Boldweight = (short)FontBoldWeight.Bold;
                    style.SetFont(font);
                    bottomRws[0].Cells[0].CellStyle = style;

                    for (var i = 0; i < topRws.Length && i < actParams.Count; i++)
                    {
                        sheet.AddMergedRegion(new CellRangeAddress(topRws[i].RowNum, topRws[i].RowNum, 0, 1));
                        topRws[i].Cells[0].SetCellValue(actParams[i].Item1);
                        topRws[i].Cells[2].SetCellValue((actParams[i].Item2 ?? "").ToString());
                    }

                    var cols = bottomRws[0].Cells;
                    cols[0].SetCellValue(Report.StringTable.RptTotal);
                    if (sumInfo != null)
                    {
                        cols[1].SetCellValue(sumInfo.IncomeRatio.ToExcelNumber());
                        cols[2].SetCellValue(sumInfo.TotalSalesInc.ToExcelNumber());
                        cols[3].SetCellValue(sumInfo.TotalSalesExc.ToExcelNumber());
                        cols[4].SetCellValue(sumInfo.TotalCostExc.ToExcelNumber());
                        cols[5].SetCellValue(sumInfo.GrossProfit.ToExcelNumber());
                        cols[6].SetCellValue(sumInfo.GrossProfitRatio.ToExcelNumber());
                        cols[7].SetCellValue(sumInfo.Quantity);
                        cols[8].SetCellValue(sumInfo.Orders);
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