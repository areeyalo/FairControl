using System.Text;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using Microsoft.Data.SqlClient;

namespace FairControlManagement.Services
{
    public class ShortageMatchingServices : IShortageMatchingServices
    {
        private readonly IFairPrintRepository _fairprintRepository;
        private readonly ILogger<IFairPrintRepository> _logger;

        public ShortageMatchingServices(IFairPrintRepository fairprintRepository, ILogger<IFairPrintRepository> logger)
        {
            _fairprintRepository = fairprintRepository;
            _logger = logger;
        }

        public async Task<ShortageCheckResult> MatchingAndShortageCheckAsync(List<string> selectedBooks, List<int> fairsIds, string empId, SqlConnection conn, SqlTransaction tran)
        {
            try
            {

                var consignMatches = await _fairprintRepository.GetAllocationAsync(selectedBooks, fairsIds);
                var orderDetails = await _fairprintRepository.GetOrderDetailsAsync(selectedBooks, fairsIds);


                var allocDict = consignMatches
                     .GroupBy(a => a.ITEM_SKU)
                     .ToDictionary(
                         g => g.Key,
                         g => g.OrderBy(a => a.PLANT == "1200" ? 0 : 1)
                               .ThenBy(a => a.SALES_NO)
                               .ToList()
                     );

                var updatedOrderDetails = new List<dynamic>();
                var errorDict = new Dictionary<string, List<float>>();
                var errorNoSaleOrder = new Dictionary<string, float>();
                var lastUsedAllocBySku = new Dictionary<string, dynamic>();
                //orderDetails จับคู่กับ consignMatches ตาม SKU
                foreach (var order in orderDetails)
                {
                    float requireQty = Convert.ToSingle(order.QTY ?? 0);

                    if (!allocDict.TryGetValue(order.ITEM_SKU, out var allocs) || !allocs.Any())
                    {
                        string key = order.ITEM_SKU;

                        if (errorNoSaleOrder.ContainsKey(key))
                            errorNoSaleOrder[key] += requireQty;
                        else
                            errorNoSaleOrder[key] = requireQty;

                        continue;
                    }


                
                    foreach (var alloc in allocs.Where(a => (a.QTY ?? 0) > 0))
                    {
                        if (requireQty <= 0) break;

                        float qtyToAssign = Math.Min(requireQty, alloc.QTY ?? 0);

                        updatedOrderDetails.Add(new
                        {
                            order.BOOK_NO,
                            order.BILL_NO,
                            order.LINE_ITEM,
                            order.BILL_DATE,
                            order.ITEM_SKU,
                            QTY = qtyToAssign,
                            order.NEW_NET_PRICE_EXCVAT,
                            order.BILL_TAX_ID,
                            order.CUSTID,
                            order.FAIR_STATEMENT_CODE,
                            order.NET_PRICE_INCVAT,
                            SALES_ITEM = alloc.SALES_ITEM,
                            SALES_NO = alloc.SALES_NO,
                            PLANT = alloc.PLANT,
                            STGE_LOC = alloc.STGE_LOC,
                            FAIR_STM_CODE = alloc.FAIR_STM_CODE,
                            FAIR_ID = alloc.FAIR_ID,
                            SOLD_TO = alloc.SOLD_TO,
                            SALES_DATE = alloc.SALES_DATE
                        }); 

                        requireQty -= qtyToAssign; // ลดจำนวน orderdetail(ขายจริง)
                        alloc.QTY -= qtyToAssign; //ลดจำนวน remain (คงเหลือ)

                        //เก็บ sales สุดท้ายที่ตัด
                        lastUsedAllocBySku[order.ITEM_SKU] = alloc;
                    }


                    if (requireQty > 0)
                    {

                        dynamic errorAlloc;

                        //เคยตัดแล้ว
                        if (lastUsedAllocBySku.TryGetValue(order.ITEM_SKU, out var lastUsed))
                        {
                            errorAlloc = lastUsed;
                        }
                        //ไม่เคยตัด
                        else
                        {

                            errorAlloc = allocs.First();
                        }
                        string key =
                            $"{order.ITEM_SKU}|" +
                            $"{errorAlloc?.SALES_NO ?? "Unknown"}|" +
                            $"{(errorAlloc?.SALES_ITEM != null ? errorAlloc.SALES_ITEM.ToString() : "Unknown")}|" +
                            $"{errorAlloc?.PLANT ?? "Unknown"}|" +
                            $"{errorAlloc?.STGE_LOC ?? "Unknown"}";

                        if (!errorDict.ContainsKey(key))
                            errorDict[key] = new List<float>();

                        errorDict[key].Add(requireQty);
                    }
                }


                var tb = new System.Text.StringBuilder();

                var groupedWithSale = errorDict.Select(kv =>
                {
                    var parts = kv.Key.Split('|');
                    //จำนวนที่ shortage
                    float requireQty = kv.Value.Sum();

                    //จำนวนที่ขายจริง
                    float soldQty = orderDetails.Where(o => o.ITEM_SKU == parts[0]).Sum(o => (float)(o.QTY ?? 0));

                    //จำนวนที่ตัดได้จริง
                    var pickQty = soldQty - requireQty;

                    return new
                    {
                        Item = parts[0],
                        PickQty = pickQty,
                        SoldQty = soldQty,
                        RequireQty = requireQty,
                        SalesNo = parts[1],
                        SalesItem = parts[2],
                        Plant = parts[3],
                        StgeLoc = parts[4]
                    };
                }).ToList();

                if (groupedWithSale.Any())
                {
                    tb.Append("<h5>Material Shortage</h5>");
                    tb.Append("<table class='table table-bordered table-striped'>");
                    tb.Append("<thead class='table-danger'><tr>");
                    tb.Append("<th>Material</th><th>Sold_Qty</th><th>Remain_Qty</th><th style='color:red'>Shortage</th><th>SaleOrder</th><th>Sales_Item</th><th>Plant</th><th>Stge_Loc</th>");
                    tb.Append("</tr></thead><tbody>");
                    foreach (var g in groupedWithSale)
                    {
                        tb.Append("<tr>");
                        tb.Append($"<td>{g.Item}</td>");
                        tb.Append($"<td>{g.SoldQty}</td>");
                        tb.Append($"<td>{g.PickQty}</td>");
                        tb.Append($"<td style='color:red'>{g.RequireQty}</td>");
                        tb.Append($"<td>{g.SalesNo}</td>");
                        tb.Append($"<td>{g.SalesItem}</td>");
                        tb.Append($"<td>{g.Plant}</td>");
                        tb.Append($"<td>{g.StgeLoc}</td>");
                        tb.Append("</tr>");
                    }
                    tb.Append("</tbody></table>");
                }

                // SKU ไม่มี SALE_ORDER
                var groupedNoSale = errorNoSaleOrder
                    .GroupBy(kv => kv.Key.Split('|')[0])
                    .Select(g => new { Item = g.Key, MissingQty = g.Sum(x => x.Value) });

                if (groupedNoSale.Any())
                {
                    tb.Append("<h5>ไม่พบ Material ที่เปิด Sales Order </h5>");
                    tb.Append("<table class='table table-bordered table-striped'>");
                    tb.Append("<thead class='table-danger'><tr>");
                    tb.Append("<th>Material</th><th>Sold_Qty</th>");
                    tb.Append("</tr></thead><tbody>");
                    foreach (var g in groupedNoSale)
                    {
                        tb.Append("<tr>");
                        tb.Append($"<td>{g.Item}</td>");
                        tb.Append($"<td>{g.MissingQty}</td>");
                        tb.Append("</tr>");
                    }
                    tb.Append("</tbody></table>");
                }


                if (groupedWithSale.Any() || groupedNoSale.Any())
                {
                    return new ShortageCheckResult
                    {
                        HasError = true,
                        ErrorType = "SALE_ERROR",
                        ErrorWithSale = errorDict,
                        ErrorNoSaleOrder = errorNoSaleOrder,
                        ErrorTableHtml = tb.ToString(),
                        OrderDetails = orderDetails,
                        UpdatedOrderDetails = updatedOrderDetails
                    };
                }


                // Export tempfiles
                var generatedFilePathsTemp = new List<GeneratedFile>();
                var orderDetailsByCustomer = updatedOrderDetails.GroupBy(o => new { o.CUSTID, BillDate = o.BILL_DATE?.Date });

                foreach (var custBillGroup in orderDetailsByCustomer)
                {
                    string custId = custBillGroup.Key.CUSTID ?? "UnknownCust";
                    DateTime billDate = custBillGroup.Key.BillDate ?? DateTime.Now;
                    string fileName = $"{custId}_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";
                    var minSalesDateRaw = custBillGroup.Min(d => d.SALES_DATE);
                    var maxSalesDateRaw = custBillGroup.Max(d => d.SALES_DATE);

                    var memoryStream = new MemoryStream();
                    using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                    {
                        writer.WriteLine("BOOK|BILL|LN|BILL_DATE|PLANT|STLG|MAT-ID|QTY|PRICE|SALES_ORDER|FTAX_ID|SALES_ITEMNO|FAIR_STM_CODE|FAIR_ID|SOLD_TO|START_SALES_DATE|END_SALES_DATE");

                        var groupedByBookBill = custBillGroup.GroupBy(d => new { d.BOOK_NO, d.BILL_NO });
                        foreach (var bookBillGroup in groupedByBookBill)
                        {
                            int lineCounter = 1;
                            foreach (var detail in bookBillGroup)
                            {
                                if (lineCounter > 99) lineCounter = 1;
                                string lineNo = lineCounter.ToString("D2");
                                string billNoFormatted = detail.BILL_NO.PadLeft(4, '0');
                                decimal qtyValue = Convert.ToDecimal(detail.QTY ?? 0f);
                                decimal priceValue = Convert.ToDecimal(detail.NEW_NET_PRICE_EXCVAT ?? 0f);
                                string qtyFormatted = qtyValue.ToString("000000000.0000");
                                string priceFormatted = priceValue.ToString("00000000000.00");
                                string salesItemFormatted = detail.SALES_ITEM.ToString("D6");

                                string FormatDateString(object dateObj)
                                {
                                    if (dateObj == null || string.IsNullOrWhiteSpace(dateObj.ToString())) return "";
                                   
                                    if (DateTime.TryParse(dateObj.ToString(), out DateTime dt))
                                    {
                                        return dt.ToString("yyyyMMdd");
                                    }
                                    return dateObj.ToString();
                                }

                                string line = string.Join("|", new[]
                                {
                              detail.BOOK_NO,
                              billNoFormatted,
                              lineNo,
                              detail.BILL_DATE?.ToString("yyyyMMdd") ?? "",
                              detail.PLANT ?? "",
                              detail.STGE_LOC ?? "",
                              detail.ITEM_SKU,
                              qtyFormatted,
                              priceFormatted,
                              detail.SALES_NO ?? "",
                              detail.BILL_TAX_ID ?? "",
                              salesItemFormatted,
                              detail.FAIR_STM_CODE,
                              detail.FAIR_ID,
                              detail.SOLD_TO,
                              FormatDateString(minSalesDateRaw), 
                              FormatDateString(maxSalesDateRaw)  

                          });
                                writer.WriteLine(line);
                                lineCounter++;
                            }
                        }
                    }

                    memoryStream.Position = 0;
                    generatedFilePathsTemp.Add(new GeneratedFile { FileName = fileName, Stream = memoryStream });

                }

                //Export sum tempfiles
                var summaryFilePaths = new List<GeneratedFile>();

                var summaryByCustomer = updatedOrderDetails.GroupBy(o => new { o.CUSTID, BillDate = o.BILL_DATE?.Date });

                foreach (var custBillGroup in summaryByCustomer)
                {
                    string custId = custBillGroup.Key.CUSTID ?? "UnknownCust";
                    DateTime billDate = custBillGroup.Key.BillDate ?? DateTime.Now;

                    string fileName = $"SUMMARY_{custId}_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";
                    var minSalesDateRaw = custBillGroup.Min(d => d.SALES_DATE);
                    var maxSalesDateRaw = custBillGroup.Max(d => d.SALES_DATE);
                    var memoryStream = new MemoryStream();
                    using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                    {
                        writer.WriteLine("BOOK|BILL|LN|BILL_DATE|PLANT|STLG|MAT-ID|QTY|PRICE|SALES_ORDER|FTAX_ID|SALES_ITEMNO|FAIR_STM_CODE|FAIR_ID|SOLD_TO|START_SALES_DATE|END_SALES_DATE");


                        var summarizedData = custBillGroup.GroupBy(d => new
                        {
                            d.BOOK_NO,
                            d.BILL_NO,
                            d.BILL_DATE,
                            d.PLANT,
                            d.STGE_LOC,
                            d.ITEM_SKU,
                            d.SALES_NO,
                            d.BILL_TAX_ID,
                            d.SALES_ITEM,
                            d.FAIR_STM_CODE,
                            d.FAIR_ID,
                            d.SOLD_TO,
                            Price = d.NEW_NET_PRICE_EXCVAT
                        }).Select(g => new
                        {
                            Data = g.Key,
                            TotalQty = (decimal)g.Sum(x => (decimal)Convert.ToDecimal(x.QTY ?? 0f)),
                            TotalPrice = (decimal)g.Sum(x => (decimal)Convert.ToDecimal(x.NEW_NET_PRICE_EXCVAT ?? 0f))
                        }).ToList();


                        var summaryGroupedByBookBill = summarizedData.GroupBy(s => new { s.Data.BOOK_NO, s.Data.BILL_NO });

                        foreach (var bookBillGroup in summaryGroupedByBookBill)
                        {
                            int summaryLineCounter = 1;
                            foreach (var item in bookBillGroup)
                            {
                                if (summaryLineCounter > 99) summaryLineCounter = 1;
                                string lineNo = summaryLineCounter.ToString("D2");

                                string qtyFormatted = item.TotalQty.ToString("000000000.0000");
                                decimal unitPrice = Convert.ToDecimal(item.Data.Price ?? 0f);
                                string priceFormatted = unitPrice.ToString("00000000000.00");
                                string salesItemFormatted = item.Data.SALES_ITEM.ToString("D6");

                                string FormatDateString(object dateObj)
                                {
                                    if (dateObj == null || string.IsNullOrWhiteSpace(dateObj.ToString())) return "";
                                    if (DateTime.TryParse(dateObj.ToString(), out DateTime dt)) return dt.ToString("yyyyMMdd");
                                    return dateObj.ToString();
                                }

                                string line = string.Join("|", new[]
                                {
                                item.Data.BOOK_NO,
                                item.Data.BILL_NO.PadLeft(4, '0'),
                                lineNo,
                                item.Data.BILL_DATE?.ToString("yyyyMMdd") ?? "",
                                item.Data.PLANT ?? "",
                                item.Data.STGE_LOC ?? "",
                                item.Data.ITEM_SKU,
                                qtyFormatted,
                                priceFormatted,
                                item.Data.SALES_NO ?? "",
                                item.Data.BILL_TAX_ID ?? "",
                                salesItemFormatted,
                                item.Data.FAIR_STM_CODE,
                                item.Data.FAIR_ID,
                                item.Data.SOLD_TO,
                                FormatDateString(minSalesDateRaw),
                                FormatDateString(maxSalesDateRaw)
                            });

                                writer.WriteLine(line);
                                summaryLineCounter++;
                            }
                        }
                    }

                    memoryStream.Position = 0;
                    summaryFilePaths.Add(new GeneratedFile { FileName = fileName, Stream = memoryStream });
                }

                // Export TAX files
                var orders = await _fairprintRepository.GetOrderTaxByBooksAndFairsAsync(selectedBooks, fairsIds);
                var custIds = await _fairprintRepository.GetDistinctCustIdsByFairIdsAsync(fairsIds);

                var generatedFilePathsTax = new List<GeneratedFile>();
                //มีข้อมูล 
                if (orders.Any())
                {
                    var ordersByCustomerBillDate = orders
                    .Where(o => o.BILL_DATE.HasValue)
                    .GroupBy(o => new { o.CUSTID, BillDate = o.BILL_DATE.Value.Date });

                    foreach (var group in ordersByCustomerBillDate)
                    {
                        string custId = string.IsNullOrEmpty(group.Key.CUSTID) ? "Unknown" : group.Key.CUSTID;
                        DateTime billDate = group.Key.BillDate;
                        string fileName = $"{custId}_TAX_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";

                        var memoryStream = new MemoryStream();
                        using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                        {
                            writer.WriteLine("BOOK|BILL|BILL_DATE|TAXINV|IDENT_ID|BRANCH_NO|TOTAMT_INCVAT|VAT|TOTAMT_EXCVAT|QTY|TEL|NAME|ADDRESS|POSTCODE");
                            foreach (var order in group)
                            {
                                string line = string.Join("|",
                                    order.BOOK_NO,
                                    order.BILL_NO,
                                    order.BILL_DATE?.ToString("yyyyMMdd") ?? "",
                                    order.BILL_TAX_ID,
                                    order.CUSTOMER_ID_CARD,
                                    order.EMP_ID,
                                    order.TOTAL_NETAMT_INCVAT,
                                    order.VAT_AMT,
                                    order.TOTAL_NETAMT_EXCVAT,
                                    order.TOTAL_QTY,
                                    order.CUST_TEL,
                                    order.CUST_NAME,
                                    order.CUST_ADDR,
                                    order.CUST_POST
                                );
                                writer.WriteLine(line);
                            }
                        }

                        memoryStream.Position = 0;
                        generatedFilePathsTax.Add(new GeneratedFile { FileName = fileName, Stream = memoryStream });
                    }
                }

                //ไม่มีข้อมูล
                foreach (var fairId in fairsIds)
                {
                    foreach (var bookNo in selectedBooks)
                    {

                        foreach (var custId in custIds)
                        {

                            var billDateList = orderDetails
                                .Where(o => o.BILL_DATE.HasValue)
                                .Select(o => o.BILL_DATE.Value.Date)
                                .Distinct()
                                .DefaultIfEmpty(DateTime.Now)
                                .ToList();

                            foreach (var billDate in billDateList)
                            {
                                string fileName = $"{custId}_TAX_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";
                                var memoryStream = new MemoryStream();


                                using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                                {
                                    // สร้างไฟล์เปล่า
                                }
                                memoryStream.Position = 0;

                                if (!generatedFilePathsTax.Any(f => f.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)))
                                {
                                    generatedFilePathsTax.Add(new GeneratedFile
                                    {
                                        FileName = fileName,
                                        Stream = memoryStream
                                    });
                                }
                            }
                        }
                    }
                }

                //delete data fairprint 
                await _fairprintRepository.DeleteFairPrintDataByFairIdsAsync(fairsIds, conn, tran);

                var sb = new System.Text.StringBuilder();
                sb.Append("<table border='1' cellpadding='5' cellspacing='0' style='border-collapse:collapse;'>");
                sb.Append("<tr style='background-color:#f2f2f2;'>");
                sb.Append("<th>ไฟล์</th>");
                sb.Append("<th>BOOK_NO</th>");
                sb.Append("<th>QTY (TXT)</th>");
                sb.Append("<th>QTY (FO)</th>");
                sb.Append("<th>NET_PRICE_INCVAT (TXT)</th>");
                sb.Append("<th>NET_PRICE_INCVAT (FO)</th>");
                sb.Append("<th>Diff QTY</th>");
                sb.Append("<th>Diff NET_PRICE_INCVAT</th>");
                sb.Append("</tr>");

                bool hasError = false;

                //Sum Order.FO
                var foSumsOrder = await _fairprintRepository.GetSumOrderByFairAndBookAsync(fairsIds, selectedBooks, conn, tran);


                //Sum Text.TXT
                decimal totalQtyTempAll = 0;
                decimal totalNetPriceExcvatTempAll = 0;
                decimal totalNetPriceIncvatTempAll = 0;
                decimal totalVatTempAll = 0;

                List<string> allBookNos = new List<string>();

                foreach (var fairId in fairsIds)
                {

                    foreach (var file in generatedFilePathsTemp)
                    {

                        var fileBookSummary = new Dictionary<string, (decimal Qty, decimal NetExcvat)>();
                        bool headerAdded = false;

                        file.Stream.Position = 0;
                        using (var reader = new StreamReader(file.Stream, Encoding.UTF8, true, 1024, true))
                        {
                            while (!reader.EndOfStream)
                            {
                                var line = reader.ReadLine();
                                if (string.IsNullOrEmpty(line)) continue;

                                var parts = line.Split('|');
                                if (parts.Length < 9) continue;

                                string bookNo = parts[0];
                                decimal qty = decimal.TryParse(parts[7], out var q) ? q : 0;  //7
                                decimal price = decimal.TryParse(parts[8], out var p) ? p : 0; //8

                                if (!fileBookSummary.ContainsKey(bookNo))
                                    fileBookSummary[bookNo] = (0, 0);

                                var current = fileBookSummary[bookNo];
                                fileBookSummary[bookNo] = (current.Qty + qty, current.NetExcvat + (price * qty));
                            }
                        }


                        foreach (var kvp in fileBookSummary)
                        {
                            string bookNo = kvp.Key;
                            decimal totalQtyTempFile = kvp.Value.Qty;
                            decimal totalVatTempFile = Math.Round(kvp.Value.NetExcvat * 0.07m, 2);
                            decimal totalNetPriceIncvatTempFile = Math.Round(kvp.Value.NetExcvat + totalVatTempFile, 0);

                            if (!foSumsOrder.TryGetValue((fairId, bookNo), out var foSum))
                                continue;

                            decimal roundedQtyTxt = totalQtyTempFile;
                            decimal roundedQtyFo = foSum.SumQty;
                            decimal roundedNetTxt = totalNetPriceIncvatTempFile;
                            decimal roundedNetFo = foSum.SumNetPriceIncvat;

                            bool qtyMismatch = roundedQtyTxt != roundedQtyFo;
                            bool netMismatch = roundedNetTxt != roundedNetFo;

                            if (qtyMismatch || netMismatch)
                            {
                                hasError = true;
                                sb.Append("<tr>");
                                if (!headerAdded)
                                {
                                    sb.Append("<tr><td colspan='8' style='background-color:#ffcccc; font-weight:bold;'>TEMP.TXT</td></tr>");
                                    headerAdded = true;
                                }
                                sb.AppendFormat("<td>{0} </td>", file.FileName);
                                sb.AppendFormat("<td>{0}</td>", bookNo);
                                sb.AppendFormat("<td{0}>{1:N2}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyTxt);
                                sb.AppendFormat("<td{0}>{1:N2}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyFo);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetTxt);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetFo);
                                sb.AppendFormat("<td>{0:N2}</td>", roundedQtyTxt - roundedQtyFo);
                                sb.AppendFormat("<td>{0:N0}</td>", roundedNetTxt - roundedNetFo);
                                sb.Append("</tr>");
                            }
                        }
                        decimal totalQtyTempFileSum = fileBookSummary.Sum(x => x.Value.Qty);
                        decimal totalNetExcvatTempFileSum = fileBookSummary.Sum(x => x.Value.NetExcvat);
                        decimal totalVatTempFileSum = Math.Round(totalNetExcvatTempFileSum * 0.07m, 2);
                        decimal totalNetIncvatTempFileSum = Math.Round(totalNetExcvatTempFileSum + totalVatTempFileSum, 0);

                        totalQtyTempAll += totalQtyTempFileSum;
                        totalNetPriceExcvatTempAll += totalNetExcvatTempFileSum;
                        totalNetPriceIncvatTempAll += totalNetIncvatTempFileSum;
                        totalVatTempAll += totalVatTempFileSum;

                        allBookNos.AddRange(fileBookSummary.Keys);
                    }
                }

                //Sum Tax.FO
                var foSumsTax = await _fairprintRepository.GetSumTaxByFairAndBookAsync(fairsIds, selectedBooks, conn, tran);


                //SUM TAX.TXT
                foreach (var fairId in fairsIds)
                {
                    foreach (var file in generatedFilePathsTax)
                    {

                        var taxFileSums = new Dictionary<string, (decimal SumQty, decimal SumNetPriceIncvat)>();
                        bool headerAdded = false;

                        file.Stream.Position = 0;
                        using (var reader = new StreamReader(file.Stream, Encoding.UTF8, true, 1024, true))
                        {
                            while (!reader.EndOfStream)
                            {
                                var line = reader.ReadLine();
                                if (string.IsNullOrEmpty(line)) continue;

                                var parts = line.Split(',');
                                if (parts.Length < 10) continue;

                                string bookNo = parts[0].Trim();
                                decimal price = decimal.TryParse(parts[6], out var p) ? p : 0;  //6
                                int qty = int.TryParse(parts[9], out var q) ? q : 0;  //9

                                if (!taxFileSums.ContainsKey(bookNo))
                                    taxFileSums[bookNo] = (0, 0);

                                taxFileSums[bookNo] = (
                                    taxFileSums[bookNo].SumQty + qty,
                                    taxFileSums[bookNo].SumNetPriceIncvat + price
                                );

                            }
                        }
                        foreach (var kv in taxFileSums)
                        {
                            string bookNo = kv.Key;
                            var fileSum = kv.Value;

                            if (!foSumsTax.TryGetValue((fairId, bookNo), out var dbSum))
                                continue;

                            int roundedQtyTxt = (int)fileSum.SumQty;
                            int roundedQtyFo = (int)dbSum.SumQty;
                            decimal roundedNetTxt = fileSum.SumNetPriceIncvat;
                            decimal roundedNetFo = dbSum.SumNetPriceIncvat;

                            bool qtyMismatch = roundedQtyTxt != roundedQtyFo;
                            bool netMismatch = roundedNetTxt != roundedNetFo;

                            if (qtyMismatch || netMismatch)
                            {
                                hasError = true;
                                if (!headerAdded)
                                {
                                    sb.Append("<tr><td colspan='8' style='background-color:#ffcccc; font-weight:bold;'>TAX.TXT</td></tr>");
                                    headerAdded = true;
                                }
                                sb.Append("<tr>");
                                sb.AppendFormat("<td>{0} </td>", file.FileName);
                                sb.AppendFormat("<td>{0}</td>", bookNo);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyTxt);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyFo);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetTxt);
                                sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetFo);
                                sb.AppendFormat("<td>{0:N0}</td>", roundedQtyTxt - roundedQtyFo);
                                sb.AppendFormat("<td>{0:N0}</td>", roundedNetTxt - roundedNetFo);
                                sb.Append("</tr>");
                            }
                        }
                    }
                }

                sb.Append("</table>");


                if (hasError)
                {
                    return new ShortageCheckResult
                    {
                        HasError = true,
                        ErrorType = "SUM_ERROR",
                        ErrorMessage = sb.ToString(),
                        OrderDetails = orderDetails,
                        UpdatedOrderDetails = updatedOrderDetails,
                        GeneratedFilePathsTemp = generatedFilePathsTemp,
                        GeneratedFilePathsTax = generatedFilePathsTax,
                        SummaryFilePaths = summaryFilePaths,
                        TotalQtyAll = totalQtyTempAll,
                        TotalNetPriceExcvatAll = totalNetPriceExcvatTempAll,
                        TotalNetPriceIncvatAll = totalNetPriceIncvatTempAll,
                        TotalVatAll = totalVatTempAll
                    };
                }
                else
                {
                    return new ShortageCheckResult
                    {
                        HasError = false,
                        OrderDetails = orderDetails,
                        UpdatedOrderDetails = updatedOrderDetails,
                        GeneratedFilePathsTemp = generatedFilePathsTemp,
                        GeneratedFilePathsTax = generatedFilePathsTax,
                        SummaryFilePaths = summaryFilePaths,
                        TotalQtyAll = totalQtyTempAll,
                        TotalNetPriceExcvatAll = totalNetPriceExcvatTempAll,
                        TotalNetPriceIncvatAll = totalNetPriceIncvatTempAll,
                        TotalVatAll = totalVatTempAll
                    };
                }
            }
            catch (Exception ex)
            {
            
                _logger.LogError(ex, "Error in MatchingAndShortageCheckAsync");
                return new ShortageCheckResult
                {
                    HasError = true,
                    ErrorType = "EXCEPTION"
                };
            }
        }
    }
}

