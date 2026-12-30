using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
using Kendo.Mvc.UI;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportSalesMatchController : BaseController
    {
        public ReportSalesMatchController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index(string mode, string lang, ReportProdMatchModel.SearchModel searchInfo)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.SearchInfo = searchInfo ?? new ReportProdMatchModel.SearchModel();
            ViewBag.Categories = Mapper.Map<List<Domain.Category>, List<CategoryModel>>(CategoryMgr.GetAllDom(this));

            return ClawView("Admin/ReportSalesMatchesIndex.cshtml");
        }

        #endregion

        #region EditProduct

        [ValidateInput(false)]
        public ActionResult EditProduct(int id, string mode, string lang)
        {
            return RedirectToAction("Input", "Product", new { id, mode, lang });
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request, ReportProdMatchModel.SearchModel searchInfo)
        {
            TrimReq(request);

            string sortField = "Quantity";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(searchInfo, sortField, sortDir);

            var ret = items.GetPage(request.Page, request.PageSize);

            return JsonEx(new DataSourceResult() { Data = ret, Total = items.Count });
        }

        List<ReportProdMatchModel> ListRaw(ReportProdMatchModel.SearchModel searchInfo, string sortField = "Quantity0", SortDirection sortDir = SortDirection.Descending)
        {
            var items = ReportMgr.ReportSalesMatch(this, searchInfo.Month, searchInfo.CategoryId, searchInfo.SupplierId, searchInfo.ManufacturerId);

            #region Sorting

            var asc = sortDir == SortDirection.Ascending;
            switch (sortField)
            {
                case "SKU":
                    items = (asc ? items.OrderBy(x => x.SKU) : items.OrderByDescending(x => x.SKU)).ToList();
                    break;
                case "SupplierName":
                    items = (asc ? items.OrderBy(x => x.SupplierName) : items.OrderByDescending(x => x.SupplierName)).ToList();
                    break;
                case "ManufacturerName":
                    items = (asc ? items.OrderBy(x => x.ManufacturerName) : items.OrderByDescending(x => x.ManufacturerName)).ToList();
                    break;
                case "Name":
                    items = (asc ? items.OrderBy(x => x.Name) : items.OrderByDescending(x => x.Name)).ToList();
                    break;
                case "Quantity0":
                    items = (asc ? items.OrderBy(x => x.Quantity0) : items.OrderByDescending(x => x.Quantity0)).ToList();
                    break;
                case "Quantity1":
                    items = (asc ? items.OrderBy(x => x.Quantity1) : items.OrderByDescending(x => x.Quantity1)).ToList();
                    break;
                case "Quantity2":
                    items = (asc ? items.OrderBy(x => x.Quantity2) : items.OrderByDescending(x => x.Quantity2)).ToList();
                    break;
                case "Quantity3":
                    items = (asc ? items.OrderBy(x => x.Quantity3) : items.OrderByDescending(x => x.Quantity3)).ToList();
                    break;
                case "StockQty":
                    items = (asc ? items.OrderBy(x => x.StockQty) : items.OrderByDescending(x => x.StockQty)).ToList();
                    break;

            }

            #endregion

            return items;
        }

        #endregion

        #region Export

        public ActionResult Export(ReportProdMatchModel.SearchModel searchInfo)
        {
            var stime = DateTime.Now;
            int year0 = stime.Year, year1 = stime.Year - 1, year2 = stime.Year - 2, year3 = stime.Year - 3;
            var fileName = "SalesMatch-" + DateTime.Now.ToString("ddMMyyyy") + ".xls";
            var list = ListRaw(searchInfo);
            HSSFWorkbook workbook = null;
            ICellStyle numStyle = null;
            Func<PropertyInfo, string> fDisp = x => x.GetDisplayName().Replace("{0}", $"{year0}").Replace("{1}", $"{year1}").Replace("{2}", $"{year2}").Replace("{3}", $"{year3}");
            ExportHelper.ToExcel(list, ref workbook, searchInfo.Month == null ? null : string.Format("{0}", new DateTime(DateTime.Now.Year, searchInfo.Month ?? 0,1).ToString("MM.yyyy")), list.SafeCount() < 500,
                new[] { "Id", "SKU", "SupplierName", "ManufacturerName", "Name", "StockQty", "Quantity0", "Quantity1", "Quantity2", "Quantity3" },
                null, fDisp, (workbk, sheet, cell) =>
                {
                    if (cell.ColumnIndex < 5) return;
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