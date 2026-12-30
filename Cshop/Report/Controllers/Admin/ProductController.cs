using AutoMapper;
using Claw.Controls.Attributes;
using Claw.Controls.Modules;
using Claw.Core;
using Claw.Core.Enumerations;
using Claw.Core.Extensions;
using Claw.Core.Interfaces;
using Claw.Core.Logs;
using Claw.Core.Utility;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.DAL.Interfaces;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Domain.Interfaces;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Gma.DataStructures.StringSearch;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using NHibernate;
using NPOI.SS.Formula.Functions;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [AdminPerm("CatalogBits", byte.MaxValue)]
    public class Product2Controller : ProductController
    {
        private const string IndexView = "Admin/ProductsIndex.cshtml";
        private const string EditView = "Admin/ProductsEdit.cshtml";

        #region Product2Controller
        public Product2Controller(IDataService ds) :
            base(ds)
        {
        }
        #endregion

        #region Input.Post

        [HttpPost]
        [ValidateInput(false)]
        //[ValidateAntiForgeryToken]
        [AdminPerm("CatalogBits", PermissionMask.Edit)]
        public ActionResult Input2([DataSourceRequest]DataSourceRequest request, ProductModel obj,
            string name, string lang, string mode)
        {
            if (obj == null) return RedirectToAction("Index", new { lang = lang, mode = mode });

            if (!obj.InlineEdit)
            {
                var validResult = ProductModel.Validate(obj, null);
                if (validResult != null && validResult.MemberNames != null)
                    foreach (var itm in validResult.MemberNames)
                        ModelState.AddModelError(itm, validResult.ErrorMessage.ModErrLocalize());
            }

            #region RemoveInputValidate

            ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.Opt.ManufacturerInput));
            ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.Opt.ProductStatusInput));
            ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.Opt.VatInput));
            ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.Opt.PropertyNameInput));
            ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.Opt.PropValNameInput));

            if (!obj.SelfDiscActive)
            {
                ModelState.RemoveKey(GetFieldName<ProductModel, int?>(m => m.SelfDiscMinQty));
                ModelState.RemoveKey(GetFieldName<ProductModel, object>(m => m.SelfDiscValue));
            }

            if (!obj.PriceCkActive)
                ModelState.RemoveKey(GetFieldName<ProductModel, OMoney>(m => m.PriceCkMinVal));

            if (!obj.PriceCkActive || !obj.PriceCkVariant)
                ModelState.RemoveKey(GetFieldName<ProductModel, string>(m => m.PriceCkUrl));

            var settings = Helper.SettingsBiz.GetSettings();

            //if (settings.Hidden.Storage2Enabled)
            //{
            //    ModelState.RemoveKey(GetFieldName<ProductModel, int>(m => m.Quantity));
            //}
            //else 
            //{
            //    ModelState.RemoveKey(GetFieldName<ProductModel, int>(m => m.Quantity1));
            //    ModelState.RemoveKey(GetFieldName<ProductModel, int>(m => m.Quantity2));
            //}

            #endregion

            #region Languages

            foreach (var itm in obj.Languages
                .Select((x, idx) => new { Val = x, Index = idx })
                .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
            {
                obj.Languages.Remove(itm.Val);
                ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                    GetFieldName<ProductModel, object>(m => m.Languages)),
                    itm.Index, obj.Languages.Count);
            }

            #endregion

            #region Variants

            if (obj.Variants != null)
            {
                Trie<DomExtensions.TrieItem> trie = null;
                for (int i = 0; i < obj.Variants.Count; i++)
                {
                    var vari = obj.Variants[i];
                    var pix = i;

                    //if (settings.Hidden.Storage2Enabled)
                    //{
                    //    ModelState.RemoveKey3(GetFieldName<ProductModel, int>(m => m.Variants[pix].Quantity),  trie: ref trie);
                    //}
                    //else
                    //{
                    //    ModelState.RemoveKey3(GetFieldName<ProductModel, int>(m => m.Variants[pix].Quantity1), trie: ref trie);
                    //    ModelState.RemoveKey3(GetFieldName<ProductModel, int>(m => m.Variants[pix].Quantity2), trie: ref trie);
                    //}

                    #region Languages

                    if (vari.Languages != null)
                        foreach (var itm in vari.Languages
                            .Select((x, idx) => new { Val = x, Index = idx })
                            .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                        {
                            vari.Languages.Remove(itm.Val);
                            ModelState.RemoveKey3(string.Format("{0}[{{0}}]",
                                GetFieldName<ProductModel, object>(m => m.Variants[pix].Languages)),
                                ref trie, itm.Index, vari.Languages.Count);
                        }
                    else vari.Languages = new List<VariantLangModel>();

                    #endregion

                    #region Images

                    if (vari.Images != null)
                        foreach (var itm in vari.Images
                            .Select((x, idx) => new { Val = x, Index = idx })
                            .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                        {
                            vari.Images.Remove(itm.Val);
                            ModelState.RemoveKey3(string.Format("{0}[{{0}}]",
                                GetFieldName<ProductModel, object>(m => m.Variants[pix].Images)),
                                ref trie, itm.Index, vari.Images.Count);
                        }
                    else vari.Images = new List<VariantImageModel>();

                    #endregion

                    #region Properties
                    if (vari.Properties != null)
                        foreach (var itm in vari.Properties
                            .Select((x, idx) => new { Val = x, Index = idx })
                            .Where(x => x.Val.IsDataModelEmpty(this)).OrderByDescending(x => x.Index).ToList())
                        {
                            vari.Properties.Remove(itm.Val);
                            ModelState.RemoveKey3(string.Format("{0}[{{0}}]",
                                GetFieldName<ProductModel, object>(m => m.Variants[pix].Properties)),
                                ref trie, itm.Index, vari.Properties.Count);
                        }
                    else vari.Properties = new List<VariantPropValModel>();
                    #endregion
                }

                foreach (var itm in obj.Variants
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.Variants.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.Variants)),
                        itm.Index, obj.Variants.Count);
                }
            }
            else obj.Variants = new List<VariantModel>();

            #endregion

            #region Images

            if (obj.Images != null)
            {
                for (int i = 0; i < obj.Images.Count; i++)
                {
                    var img = obj.Images[i];
                    if (img.Languages != null)
                        foreach (var itm in img.Languages
                            .Select((x, idx) => new { Val = x, Index = idx })
                            .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                        {
                            var pix = i;
                            img.Languages.Remove(itm.Val);
                            ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                                GetFieldName<ProductModel, object>(m => m.Images[pix].Languages)),
                                itm.Index, img.Languages.Count);
                        }
                    else img.Languages = new List<ImageLangModel>();
                }

                foreach (var itm in obj.Images
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.Images.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.Images)),
                        itm.Index, obj.Images.Count);
                }
            }
            else obj.Images = new List<ImageModel>();

            #endregion

            #region Bundlings
            if (obj.Bundlings != null)
                foreach (var itm in obj.Bundlings
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.Bundlings.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.Bundlings)),
                        itm.Index, obj.Bundlings.Count);
                }

            #endregion

            #region Accessories

            if (obj.Accessories != null)
                foreach (var itm in obj.Accessories
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.Accessories.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.Accessories)),
                        itm.Index, obj.Accessories.Count);
                }
            else obj.Accessories = new List<ProductAccessoryModel>();

            #endregion

            #region SerialNumbers

            if (obj.SerialNumbers != null)
                foreach (var itm in obj.SerialNumbers
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.SerialNumbers.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.SerialNumbers)),
                        itm.Index, obj.SerialNumbers.Count);
                }
            else obj.SerialNumbers = new List<ProductSerialModel>();

            #endregion

            #region ExtraInformation

            if (obj.ExtraInformation != null)
                foreach (var itm in obj.ExtraInformation
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.Id == 0).OrderByDescending(x => x.Index).ToList())
                {
                    obj.ExtraInformation.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.ExtraInformation)),
                        itm.Index, obj.ExtraInformation.Count);
                }
            else obj.ExtraInformation = new List<ProductExtraInformationModel>();

            #endregion

            #region TechSVals

            if (obj.TechSVals != null)
            {
                foreach (var itm in obj.TechSVals
                    .Select((x, idx) => new { Val = x, Index = idx })
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    obj.TechSVals.Remove(itm.Val);
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.TechSVals)),
                        itm.Index, obj.TechSVals.Count);
                }
            }
            else obj.TechSVals = new List<ProductTechSValModel>();

            #endregion

            #region CGroupDiscounts

            if (obj.CGroupDiscounts != null)
                foreach (var itm in obj.CGroupDiscounts
                    .Select((x, idx) => new {Val = x, Index = idx})
                    .Where(x => x.Val.IsDataModelEmpty).OrderByDescending(x => x.Index).ToList())
                {
                    ModelState.RemoveKey(string.Format("{0}[{{0}}]",
                        GetFieldName<ProductModel, object>(m => m.CGroupDiscounts)),
                        itm.Index, obj.Languages.Count);
                }
            else obj.CGroupDiscounts = new List<ProductCGroupDiscModel>();

            #endregion

            #region InlineEdit

            if (obj.InlineEdit && obj.Id != 0)
            {
                obj = CopyValidate(obj, Product.DAL.ProductMgr.Get(this, obj.Id), (nVal, oVal) =>
                {
                    nVal.InlineEdit = true;
                    nVal.SetName(name);
                    TryValidateModel(nVal.GetLang());
                });
                //obj.Information.InitLink(obj, Request);
            }

            #endregion

            #region Main

            if (!obj.InlineEdit && !QParam.IsFontEnd) obj.ValidateVariantDelete(this, ModelState);

            if (ModelState.ModLocalize().IsValid)
            {
                var isFontEnd = QParam.IsFontEnd;
                obj.Image = obj.Images.FirstOrDefault(m => m.Key == obj.ImageKey);

                #region MoveFile

                try
                {
                    var tmpPath = ModuleUrl.TempFolder.ResolveClientUrl();
                    if (obj.AttachFile != null && obj.AttachFile.StartsWith(tmpPath))
                        obj.AttachFile = MoveFile(ModuleUrl.AttachmentFolder, ModuleUrl.TempFolder, obj.AttachFile);

                    foreach (var img in obj.Images)
                    {
                        if (img.FsUrl.StartsWith(tmpPath))
                            img.FileName = MoveFile(ModuleUrl.ImageFolder, ModuleUrl.TempFolder, img.FsUrl);
                    }

                    foreach (var vari in obj.Variants)
                    {
                        if (SettingsBiz.GetSettings().Hidden.VariantMultiImage)
                        {
                            foreach (var img in vari.Images)
                            {
                                if (img.FsUrl.StartsWith(tmpPath))
                                    img.FileName = MoveFile(ModuleUrl.ImageFolder, ModuleUrl.TempFolder, img.FsUrl);
                            }

                            var fImg = vari.Images.OrderBy(x => x.DisplayOrder).FirstOrDefault();
                            vari.Image = fImg == null ? null : fImg.FileName;
                        }
                        else
                            if (vari.ImageFsUrl != null && vari.ImageFsUrl.StartsWith(tmpPath))
                                vari.Image = MoveFile(ModuleUrl.ImageFolder, ModuleUrl.TempFolder, vari.ImageFsUrl);
                    }
                }
                catch (Exception er)
                {
                    LogErr(er); goto LB_ERR;
                }

                #endregion

                #region DownloadImage

                #region Images
                for (int i = 0; i < obj.Images.Count; i++)
                {
                    var img = obj.Images[i];
                    if (Regex.IsMatch(img.FsUrl, @"^http(s)?://"))
                    {
                        var url = img.FsUrl;
                        if (SaveUrl(obj.Id + "-" + img.Id + "-" + Regex.Replace(obj.Alias ?? "", "[^a-zA-Z0-9]+", ""),
                            ref url, ModuleUrl.ImageFolder, ModuleUrl.ThumbFolder))
                        {
                            img.FileName = url;
                        }
                        else
                        {
                            ModelState.AddModelError(m => m.Images[i].FileName, obj, StringTable.ErrMsgSaveImageUrl(img.FileName));
                            goto LB_ERR;
                        }
                    }
                }
                #endregion

                #region Variants
                for (int k = 0; k < obj.Variants.Count; k++)
                {
                    var vari = obj.Variants[k];
                    for (int i = 0; i < vari.Images.Count; i++)
                    {
                        var img = vari.Images[i];
                        if (Regex.IsMatch(img.FsUrl, @"^http(s)?://"))
                        {
                            var url = img.FsUrl;
                            if (SaveUrl(obj.Id + "-" + vari.Id + "-" + img.Id + "-" + Regex.Replace(obj.Alias ?? "", "[^a-zA-Z0-9]+", ""),
                                ref url, ModuleUrl.ImageFolder, ModuleUrl.ThumbFolder))
                            {
                                img.FileName = url;
                            }
                            else
                            {
                                ModelState.AddModelError(m => m.Variants[k].Images[i].FileName, obj, StringTable.ErrMsgSaveImageUrl(img.FileName));
                                goto LB_ERR;
                            }
                        }
                    }
                }
                #endregion

                #endregion

                var db = new SeparatedDb();
                db.GetSession().FlushMode = FlushMode.Commit;
                var trans = db.GetSession().BeginTransaction();

                foreach (var itm in obj.TechSVals.Where(x => (x.TechSpecValId ?? 0) == 0))
                {
                    var tsVal = new TechSpecValModel() { Value = itm.TechSpecValName, TechSpecId = itm.TechSpecId };
                    TechSpecValMgr.SaveorUpdate(db, tsVal, false);
                    itm.TechSpecValId = tsVal.Id;
                }

                if (Product.DAL.ProductMgr.SaveorUpdate(db, obj, isFontEnd, Request, false))
                {
                    trans.Commit();

                    if (!obj.InlineEdit) SetViewMsgInput(true);
                    obj.Variants.Select(x => x.Location).Concat(new[] { obj.Location })
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Distinct(x => x.ToLower().Trim())
                        .Action(x => LocationMgr.SaveorUpdate(this, new LocationModel() { Name = x }));
                }
                else goto LB_ERR;

                var selfReload = QParam.GetField<bool>("selfReload", false, true);
                var refPartId = QParam.GetField<string>("refPartId", false, true);
                var query = new NameValueCollection(Request.QueryString);

                query.Remove("selfReload");
                query.Remove("refPartId");

                if (!obj.InlineEdit && selfReload)
                    return Redirect(ModuleUrl.AdminUrl("bundleproduct", "Input", obj.Id) + "?" + query.AllKeys.Select(m => string.Format("{0}={1}", m, query[m])).ToString("&") + (refPartId.IsNullOrEmpty() ? "" : ("#" + refPartId)));

                return obj.InlineEdit
                    ? Json(new[] { obj }.ToDataSourceResult(request, ModelState))
                    : RedirectToAction(isFontEnd ? "Input" : "Index",
                        new { id = isFontEnd ? (int?)obj.Id : null, lang, mode });
            }
            #endregion

        LB_ERR:
            #region Error
            if (obj.InlineEdit)
                ModelState.TransformModelError<ProductModel>((field, dispName, modelErr) =>
                    string.Format("[{0}] {1}", dispName, modelErr.ErrorMessage));
            else
            {
                SetViewMsgInput(false);
                ViewBag.Languages = LanguageMgr.GetAll();
                ViewBag.Settings = GetSettings();
                ViewBag.Statuses = StatusMgr.GetAll(this, obj.Id);
                ViewBag.Vats = VatMgr.GetAll(this, true);
                var props = ViewBag.Properties = PropertyMgr.GetAll(this, true);
                ViewBag.Manufacturers = Product.DAL.ManufacturerMgr.GetAll(this, obj.Id, true);
                ViewBag.Currencies = GetSettings().Hidden.SingleCurrency ? new List<CurrencyModel>() : CurrencyMgr.GetAll(this);

                if (obj.Type == ProductType.Normal)
                {
                    obj.InitVariants(this, true, true);
                    obj.Variants.Action(x => x.InitProperties(this, props, true));

                    var templVar = ViewBag.TemplVariant = new VariantModel()
                    {
                        Languages = new List<VariantLangModel>(),
                        Images = new List<VariantImageModel>()
                    };
                    templVar.InitProperties(this, props);
                }
                else
                {
                    obj.InitBundlings(this, true);
                    ViewBag.TemplBundling = new ProductBundleModel();
                }

                ViewBag.TemplAccessory = new ProductAccessoryModel();

                obj.InitRelationIds();
                obj.InitAccessories(this, true);
                obj.InitTechSVals(this, true);
                obj.InitRecurringDiscounts(this);
            }
            #endregion

            return obj.InlineEdit
                ? Json(new[] { obj }.ToDataSourceResult(request, ModelState))
                : ClawView(EditView, obj);
        }

        #endregion

    }
}



