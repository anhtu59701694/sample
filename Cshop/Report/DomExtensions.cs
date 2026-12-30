using System.Linq;
using AutoMapper;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Models;
using System.Collections.Generic;
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.IO;
using Gma.DataStructures.StringSearch;
using System.Web.Mvc;
using System.Diagnostics;

namespace Claw.Modules.Eshop
{
    internal static class DomExtensions
    {
        #region Save
        public static void Save(this List<ReportInvoiceModel> lst, IDB db)
        {
            lst = lst == null ? null : lst.Where(m => m.Id != 0).ToList();

            if (lst.SafeCount() == 0) return;

            var diOrder = BaseMgr.GetList<Domain.Order>(db, lst.Select(m => m.OrderId).ToList()).ToDictionary(m => m.Id, m => m);
            var diRpt = BaseMgr.GetList<OrderRpt>(db, lst.Select(m => m.OrderId).ToList()).ToDictionary(m => m.Id, m => m);
            var ret = lst.Where(m => !diRpt.ContainsKey(m.OrderId)).Select(m =>
            {
                var type = diOrder[m.OrderId].Type;
                var itm = new OrderRpt()
                {
                    Id = m.OrderId,
                    CashRegisterId = diOrder[m.OrderId].CashRegisterNumber,
                    Type = type,
                    ReportDate = diOrder[m.OrderId].ReportDate.Value,
                    ReportYear = diOrder[m.OrderId].ReportDate.Value.Year,
                    ReportMonth = diOrder[m.OrderId].ReportDate.Value.Month,
                    ReportDay = diOrder[m.OrderId].ReportDate.Value.Day,
                    Credited = diOrder[m.OrderId].Credited,
                    GiftcardSales = m.GiftCardSales,
                    CardType = m.CardType,
                    CardAmount = m.CardAmount,
                    VatTotal = m.Vats.Sum(z => ((decimal?)z.Total2) ?? 0),
                    OrderTotalExcl = m.Vats.Sum(z => ((decimal?)z.Total3) ?? 0),
                    Timestamp = DateTime.Now,
                };

                itm.OrderRptVats = m.Vats.Where(z => !z.Total.IsNull()).Select(z => new OrderRptVat()
                {
                    OrderRpt = itm,
                    PaymentCost = z.PaymentCost,
                    ShippingCost = z.ShippingCost,
                    Vat = z.Value,
                    Total = z.Total,
                }).ToList();

                itm.OrderRptPays = m.PaymentMethods.Where(z => !z.Total.IsNull()).Select(z => new OrderRptPay()
                {
                    OrderRpt = itm,
                    Total = z.Total + (z.Id == 20 || type.InList(OrderType.Pos) ? 0 : m.ShippingCost + m.PaymentCost),
                    GiftcardSales = z.TotalGcSales ?? 0,
                    PaymentMethod = db.DataService.GetObject<PaymentMethod>(z.Id)
                }).ToList();
                return itm;
            }).ToList();

            if (ret.Count != 0) 
                BaseMgr.SaveOrUpdate(db, ret);
        }
        #endregion

        #region ParseTerminalReconciliation
        public static List<ZTreportModel.TerminalReconciliation> ParseTerminalReconciliation(this string value)
        {
            var ret = new List<ZTreportModel.TerminalReconciliation>();

            if (value.IsNullOrEmpty()) return ret;

            if (value.IndexOf("\r\n") == -1)
                value = value.Replace("\n", "\r\n");

            var finfo = new NumberFormatInfo() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberDecimalDigits = 2 };
            string patB = "\r\nAvstemming\r\n", patE = "\r\n------------------------\r\n";
            var idxB = value.IndexOf(patB, StringComparison.OrdinalIgnoreCase);
            var idxE = value.IndexOf(patE, StringComparison.OrdinalIgnoreCase);

            var body = idxB != -1 && idxE != -1 && idxE > idxB + patB.Length ? value.Substring(idxB + patB.Length, idxE - idxB - patB.Length) : null;
            var matches = body == null ? null : Regex.Matches(body, @"\r\n(?<name>\S+)\s+(?<count>\d+)\r\n(?<nsum>\S+)\s+(?<total>\S+)\r\n", RegexOptions.IgnoreCase | RegexOptions.Compiled);

            if (matches == null || matches.Count == 0) return ret;

            foreach (Match x in matches)
            {
                var name = x.Groups["name"].Value;
                var count = x.Groups["count"].Value;
                var nsum = x.Groups["nsum"].Value;
                var total = x.Groups["total"].Value;

                ret.Add(new ZTreportModel.TerminalReconciliation()
                {
                    Name = name,
                    Count = int.Parse(count),
                    Total = (decimal)double.Parse(total, NumberStyles.Number, finfo)
                });
            }

            return ret;
        }
        #endregion
        
        #region ParseTerminalTrans
        public static System.Tuple<string, double?> ParseTerminalTrans(this string value)
        {
            if (value.IsNullOrEmpty()) return null;

            if (value.IndexOf("\r\n") == -1)
            {
                if (value.IndexOf("\n") != -1) value = value.Replace("\n", "\r\n");
                else if (value.IndexOf("\r") != -1) value = value.Replace("\r", "\r\n");
            }

            var finfo = new NumberFormatInfo() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberDecimalDigits = 2 };
            try
            {
                if (value.StartsWith("Bax", StringComparison.OrdinalIgnoreCase))
                {
                    var sr = new StringReader(value);

                    sr.ReadLine(); sr.ReadLine(); sr.ReadLine();

                    var name = sr.ReadLine().Trim(); sr.Close();

                    string patB = "\r\nKJØP\r\nNOK", patE = "\r\nGODKJENT";
                    var idxB = value.IndexOf(patB, StringComparison.OrdinalIgnoreCase);
                    var idxE = value.IndexOf(patE, StringComparison.OrdinalIgnoreCase);
                    var total = idxB != -1 && idxE != -1 && idxE > idxB + patB.Length ? value.Substring(idxB + patB.Length, idxE - idxB - patB.Length).Trim() : null;
                    if (total.IsNullOrEmpty())
                    {
                        BaseMgr.LogErr(new Exception(value));         
                        return new System.Tuple<string, double?>(name, null);
                    }
                    else return new System.Tuple<string, double?>(name, double.TryParse(total, NumberStyles.Number, finfo, out _) ? double.Parse(total, NumberStyles.Number, finfo) : (double?)null);
                }

                if (value.StartsWith("ReferenceNumber", StringComparison.OrdinalIgnoreCase))
                {
                    string patB = "\r\nApplicationName", patE = "\r\nAuthorizationCode";
                    var idxB = value.IndexOf(patB, StringComparison.OrdinalIgnoreCase);
                    var idxE = value.IndexOf(patE, StringComparison.OrdinalIgnoreCase);
                    var name = idxB != -1 && idxE != -1 && idxE > idxB + patB.Length ? value.Substring(idxB + patB.Length, idxE - idxB - patB.Length).Trim(':', '=', ' ').Trim() : null;
                    if (name.IsNullOrEmpty())
                    {
                        BaseMgr.LogErr(new Exception(value));
                        return null;
                    }
                    else return new System.Tuple<string, double?>(name, null);
                }

                int idxBax = 0;
                if (-1 != (idxBax = value.IndexOf("\r\nBAX:", StringComparison.OrdinalIgnoreCase)))
                {
                    var value2 = value.Substring(idxBax + 2);
                    var sr = new StringReader(value2);

                    sr.ReadLine(); sr.ReadLine(); sr.ReadLine();

                    var name = sr.ReadLine().Trim(); sr.Close();

                    string patB = "\nPURCHASE\nAMOUNT   NOK", patE = "\n\nTRANS. CURRENCY";
                    var idxB = value2.IndexOf(patB, StringComparison.OrdinalIgnoreCase);
                    var idxE = value2.IndexOf(patE, StringComparison.OrdinalIgnoreCase);
                    var total = idxB != -1 && idxE != -1 && idxE > idxB + patB.Length ? value2.Substring(idxB + patB.Length, idxE - idxB - patB.Length).Trim() : null;
                    if (total.IsNullOrEmpty()) return new System.Tuple<string, double?>(name, null);
                    else return new System.Tuple<string, double?>(name, double.Parse(total.Trim(), NumberStyles.Number, finfo));
                }

                BaseMgr.LogErr(new Exception(value));
            }
            catch (Exception err)
            {
                BaseMgr.LogErr(err);
            }
            return null;
        }
        #endregion

        #region TransformCard
        public static string TransformCard(this string value)
        {
            if (value.IsNullOrEmpty()) return value;

            if (value.IndexOf("Visa", StringComparison.OrdinalIgnoreCase) != -1) return "Visa";

            if (value.IndexOf("Mastercard", StringComparison.OrdinalIgnoreCase) != -1) return "Mastercard";

            return value;
        }
        #endregion

        #region GetListEx
        public static List<Tval> GetListEx<Tval, Tid>(this List<Tid> ids, int chunkSize, Func<List<Tid>, IEnumerable<Tval>> fData)
        {
            var ret = new List<Tval>();

            for (var i = 0; i < ids.Count; i += chunkSize)
            {
                var tmpIds = new List<Tid>();
                for (var z = i; z < i + chunkSize && z < ids.Count; z++) tmpIds.Add(ids[z]);
                var tmpRet = fData(tmpIds);
                if (tmpRet != null) ret.AddRange(tmpRet);
            }

            return ret;
        }
        #endregion

        #region GetLastQtyLog
        public static List<ReportInventoryModel> GetLastQtyLog(this List<ReportInventoryModel> list, IDB db)
        {
            if (list.SafeCount() == 0) return list;

            var hSql = string.Format(@"
            select Id, Product.Id, Variant.Id, Quantity, Reason, CreatedDate
            from {0} 
            where Id in (
                select max(Id) as MaxId
                from {0} as qlog
                where Product.Id in ({{0}})
                and Reason in ({1}, {2})
                and RefId is null and Quantity > 0
                group by Product.Id, Variant.Id
            ) ", typeof(ProdQtyLog).FullName, ProdQtyLogReason.FirstCreation.Val(), ProdQtyLogReason.Supplied.Val());

            return list.GetListEx(100, lst =>
            {
                if (lst.Count != 0) {
                    var tmpLst = BaseMgr.GetList<object[]>(db, string.Format(hSql, lst.Select(m => m.Id).ToString(", "))).Select(m => new
                    {
                        Id = m[0].SafeChangeType<int>(), ProductId = m[1].SafeChangeType<int>(), VariantId = m[2].SafeChangeType<int?>(),
                        Quantity = m[3].SafeChangeType<int>(), Reason = m[4].SafeChangeType<int>(), CreatedDate = m[5].SafeChangeType<DateTime>(),
                    }).ToList();
                    try
                    {
                        var diQtyLog = tmpLst
                            .ToDictionary(m => string.Format("{0}:{1}", m.ProductId, m.VariantId ?? 0), m => m);
                        
                        lst.Action(m => m.LastQtyLog = diQtyLog.SafeGet(string.Format("{0}:{1}", m.Id, m.VariantId ?? 0)).
                            SafeProp(z => string.Format("{0}: {1}{2} on {3}", typeof(ProdQtyLogReason).LocalizeEnumValue(z.Reason), z.Quantity >= 0 ? '+' : '-', z.Quantity, new ODateTime(z.CreatedDate).TextF)));
                    }
                    catch (Exception ex) 
                    {
                        throw new Exception(string.Format(hSql, lst.Select(m => m.Id).ToString(", ")) + ";\r\n\r\n" + tmpLst.Select(m => new { Key = string.Format("P{0}:V{1}", m.ProductId, m.VariantId ?? 0), m }).GroupBy(m => m.Key).Where(m => m.Count() > 1).Select(m => m.Select(z => $"Id{z.m.Id}-{z.Key}").ToString(",")).ToString("; "), ex);
                    }
                }
                return lst;
            });
        }
        #endregion

        #region RemoveKey3.ModelState
        public class TrieItem
        {
            public string Value;
            public TrieItem(string value) { Value = value; }
        }
        /// <summary>remove items in modelState by prefix and shift indexes down 1 unit to remove the gap</summary>
        public static void RemoveKey3(this ModelStateDictionary modelState, string prefix, ref Trie<TrieItem> trie,
            int index = -1, int maxIndex = -1, bool matchExact = false, int? staticPrefixBackOffset = null)
        {

            var staticPbo = staticPrefixBackOffset;
            var staticPrefix = staticPbo == null ? null : prefix.Substring(0, prefix.Length - (staticPbo ?? 0));
            //var keyList = staticPrefix == null ? modelState.Keys.ToList() : modelState.Keys.Where(x => x.StartsWith(staticPrefix)).ToList();
            if (trie == null)
            {
                trie = new Trie<TrieItem>();
                if (staticPrefix == null)
                    foreach (var key in modelState.Keys) trie.Add(key, new TrieItem(key));
                else
                    foreach (var key in modelState.Keys.Where(x => x.StartsWith(staticPrefix))) trie.Add(key, new TrieItem(key));
            }
            var dkey = (index == -1 ? prefix : string.Format(prefix, index));
            int remCount = 0;
            var kk = matchExact ? trie.Retrieve(dkey).Where(m => m.Value != null && m.Value.EqualsIgCase(dkey)).ToList() : trie.Retrieve(dkey).Where(m => m.Value != null).ToList();
            foreach (var key in kk.OrderBy(x => x.Value).ToArray())
            {
                modelState.Remove(key.Value); key.Value = null; /*keyList.Remove(key);*/ remCount++;
            }

            //shift indexes down by 1
            if (remCount != 0 && index != -1 && maxIndex != -1)
                for (int i = index + 1; i <= maxIndex; i++)
                {
                    string d2Key = string.Format(prefix, i), n2Key = string.Format(prefix, i - 1);
                    var kk3 = trie.Retrieve(d2Key).Where(m => m.Value != null).ToList();
                    foreach (var m2Key in kk3.ToArray())
                    {
                        var val = modelState[m2Key.Value];
                        if (val == null && Debugger.IsAttached) Debugger.Break();
                        var newKey = m2Key.Value.Replace(d2Key, n2Key);
                        modelState.Add(newKey, val); trie.Add(newKey, new TrieItem(newKey)); //keyList.Add(newKey);
                        //modelState.RemoveKey(m2Key, -1, -1, true);
                        modelState.Remove(m2Key.Value); m2Key.Value = null; //keyList.Remove(m2Key);
                    }
                }
        }
        #endregion

    }
}
