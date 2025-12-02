using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Repositories
{
    public class ImportSaveRepository : IImportSaveRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;

        public ImportSaveRepository(fairdatabaseContext context, IMasterDataServices masterDataServices)
        {
            _context = context;
            _masterDataServices = masterDataServices;

        }
        public List<ImportFile> GetTempFiles()
        {
            return _context.ImportFiles.Where(x => x.FLAG_DEL != "1").ToList();
        }

        public List<ImportTempTotalFile> GetTempTotalFiles()
        {
            return _context.ImportTempTotalFile.Where(x => x.FLAG_DEL != "1").ToList();
        }

        public List<ImportTempOrderFile> GetTempOrderFiles()
        {
            return _context.ImportTempOrderFile.Where(x => x.FLAG_DEL != "1").ToList();
        }

        public List<ImportTempTaxFile> GetTempTaxFiles()
        {
            return _context.ImportTempTaxFile.Where(x => x.FLAG_DEL != "1").ToList();
        }

        public void InsertUploadsFile()
        {
            string sql = @"
                INSERT INTO FCM_FILES (FILE_ID, FILE_NAME, CREATED_BY, NUM_SHEET, FILE_STATUS, CREATED_ON, FILE_PATH, FAIR_ID, 
                                        TOTAL_BILL, TOTAL_QTY, TOTAL_AMOUNT,BILL_DATE, TOTAL_BILLTAX, SUM_AMT_BILLTAX, FLAG_DEL, 
                                        FAIR_STATEMENT_CODE,TOTAL_QTY_BILLTAX, FAIR_HEAD_TYPE, STEP_ID,BOOK_NO,TOTAL_AMT_EXCVAT,CUSTID,SUM_EXCAMT_BILLTAX)
                SELECT FILE_ID, FILE_NAME, CREATED_BY, NUM_SHEET, FILE_STATUS, CREATED_ON, FILE_PATH, FAIR_ID, 
                       TOTAL_BILL, TOTAL_QTY, TOTAL_AMOUNT,BILL_DATE, TOTAL_BILLTAX, SUM_AMT_BILLTAX, FLAG_DEL, FAIR_STATEMENT_CODE,TOTAL_QTY_BILLTAX, 
                       FAIR_HEAD_TYPE, STEP_ID ,BOOK_NO,TOTAL_AMT_EXCVAT ,CUSTID,SUM_EXCAMT_BILLTAX 
                FROM FCM_TEMP_FILES
                WHERE FLAG_DEL != '1'";

            _context.Database.ExecuteSqlRaw(sql);
        }
        public void InsertTotalFiles()
        {
            string sql = @"
                INSERT INTO FCM_ORDER_HEAD (BOOK_NO, BILL_NO, BILL_DATE, TOTAL_QTY, TOTAL_AMT_INCVAT, TOTAL_NETAMT_INCVAT, 
                                            CUST_PAY_AMT, CASHSHIRE_NAME, PAYMENT_TYPE, CREDITCARD_NO, COMPANY, EMP_ID, 
                                            BILL_TAX_ID, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, BILL_DATE, TOTAL_QTY, TOTAL_AMT_INCVAT, TOTAL_NETAMT_INCVAT, CUST_PAY_AMT, CASHSHIRE_NAME, 
                       PAYMENT_TYPE, CREDITCARD_NO, COMPANY, EMP_ID, BILL_TAX_ID, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_TOTAL_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT);";


            _context.Database.ExecuteSqlRaw(sql);
        }
        public void InsertOrderFiles()
        {
            string sql = @"
                INSERT INTO FCM_ORDER_DETAIL (BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, TOTAL_QTY, ITEM_SKU, PRICE_BEF_DIS_INCVAT, 
                                            NETPRICE_INCVAT, AMOUNT_INVAT, DISCOUNT, NETAMOUNT_INCVAT, EMP_ID, DOCUMENT, 
                                            BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, TOTAL_QTY, ITEM_SKU, PRICE_BEF_DIS_INCVAT, NETPRICE_INCVAT, 
                       AMOUNT_INVAT, DISCOUNT, NETAMOUNT_INCVAT, EMP_ID, DOCUMENT, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_ORDER_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT);";

            _context.Database.ExecuteSqlRaw(sql);
        }

        public void InsertTaxFiles()
        {
            string sql = @"
                INSERT INTO FCM_ORDER_TAX (BOOK_NO, BILL_NO, BILL_DATE, BILL_TAX_ID, CUSTOMER_ID_CARD, EMP_ID, 
                                           TOTAL_NETAMT_INCVAT, VAT_AMT, TOTAL_NETAMT_EXCVAT, TOTAL_QTY, CUST_TEL, 
                                           CUST_NAME, CUST_ADDR, CUST_POST, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, BILL_DATE, BILL_TAX_ID, CUSTOMER_ID_CARD, EMP_ID, TOTAL_NETAMT_INCVAT, VAT_AMT, 
                       TOTAL_NETAMT_EXCVAT, TOTAL_QTY, CUST_TEL, CUST_NAME, CUST_ADDR, CUST_POST, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_TAX_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT)";


            _context.Database.ExecuteSqlRaw(sql);
        }

        public void DeleteTempFiles()
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_FILES WHERE FLAG_DEL != '1'"); 
        }

        public void DeleteTempTotalFiles()
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_TOTAL_FILES WHERE FLAG_DEL != '1'");

        }
        public void DeleteTempOrderFiles()
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_ORDER_FILES WHERE FLAG_DEL != '1'");

        }
        public void DeleteTempTaxFiles()
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_TAX_FILES WHERE FLAG_DEL != '1'");
        }

        public List<ImportOrderFile> GetSavedOrder(string bookNo)
        {
            return _context.ImportOrderFile
                .Where(x => x.BOOK_NO == bookNo && x.FLAG_DEL != "1")
                .ToList();
        }

        public void DeleteTempOrderItems(List<ImportTempOrderItem> items)
        {
            _context.ImportTempOrderItem.RemoveRange(items);
            _context.SaveChanges();
        }
        public int CountUploadsFile() => _context.UploadsFile.Count(x => x.FLAG_DEL != "1");

        public int CountTotalFile() => _context.ImportTotalFile.Count(x => x.FLAG_DEL != "1");
        public int CountOrderFile() => _context.ImportOrderFile.Count(x => x.FLAG_DEL != "1");
        public int CountTaxFile() => _context.ImportTaxFile.Count(x => x.FLAG_DEL != "1");

        public IDbContextTransaction BeginTransaction()
        {
            return _context.Database.BeginTransaction();
        }

        public List<ImportTempOrderItem> SplitQtyAndCalculateVAT(List<ImportTempOrderFile> tempOrderFiles, out string vatErrorMessage)
        {
            vatErrorMessage = "";
            var bookBillKeys = tempOrderFiles
                .Select(t => $"{t.BOOK_NO}::{t.BILL_NO}")
                .OrderBy(x => x.Split("::")[0])
                .ThenBy(x => x.Split("::")[1])
                .ToList();

            var orderDetails = _context.ImportOrderFile
                .Where(o => o.FLAG_DEL != "1" && o.BILL_STATUS != "cancelled")
                .AsEnumerable()
                .Where(o => bookBillKeys.Contains($"{o.BOOK_NO}::{o.BILL_NO}"))
                .ToList();

            var groupedOrders = orderDetails
                .GroupBy(o => new { o.BOOK_NO, o.BILL_NO })
                .ToList();

            List<ImportTempOrderItem> allTempItems = new List<ImportTempOrderItem>();

            foreach (var group in groupedOrders)
            {
                int lineItemCounter = 10;

                foreach (var item in group)
                {
                    for (int i = 0; i < item.TOTAL_QTY; i++)
                    {
                        decimal priceBefDisIncVat = item.PRICE_BEF_DIS_INCVAT;
                        decimal priceBefDisExcVat = Math.Round((priceBefDisIncVat * 100) / 107, 2);
                        decimal netPriceIncVat = item.NETPRICE_INCVAT;
                        decimal vatPerItem = Math.Round((item.NETPRICE_INCVAT * 7) / 107, 2);
                        decimal netPriceExcVat = netPriceIncVat - vatPerItem;

                        var tempItem = new ImportTempOrderItem
                        {
                            ORD_DETAIL_ID = item.ORD_DETAIL_ID,
                            BOOK_NO = item.BOOK_NO,
                            BILL_NO = item.BILL_NO,
                            LINE_ITEM = lineItemCounter,
                            QTY = 1,
                            PRICE_BEF_DIS_INCVAT = priceBefDisIncVat,
                            PRICE_BEF_DIS_EXCVAT = priceBefDisExcVat,
                            NET_PRICE_INCVAT = netPriceIncVat,
                            NET_PRICE_EXCVAT = netPriceExcVat,
                            VAT_AMT = vatPerItem,
                            ADJUST_VAT = 0,
                            NEW_ADJUST_VAT = 0,
                            NEW_VAT_AMT = 0,
                            NEW_NET_PRICE_EXCVAT = 0,
                            FLAG_DEL = "0"
                        };

                        allTempItems.Add(tempItem);
                        lineItemCounter += 10;
                    }
                }
            }

    
            var groupedItems = allTempItems.GroupBy(o => new { o.BOOK_NO, o.BILL_NO }).ToList();

            foreach (var group in groupedItems)
            {
                var sumVatLineItems = group.Sum(a => a.VAT_AMT);
                decimal totalNetPriceIncVat = group.Sum(o => o.NET_PRICE_INCVAT);
                decimal sumVatBill = Math.Round(totalNetPriceIncVat * 7 / 107, 2);
                decimal totalNetPriceExcVat = totalNetPriceIncVat - sumVatBill;
                decimal diff = sumVatBill - sumVatLineItems;


                var firstNonFreeItem = group.FirstOrDefault(a => a.NET_PRICE_EXCVAT > 0);

                if (firstNonFreeItem != null)
                {
                    if (diff != 0)
                    {
                        firstNonFreeItem.ADJUST_VAT = diff;
                        firstNonFreeItem.NEW_ADJUST_VAT = -diff;
                        firstNonFreeItem.NEW_VAT_AMT = firstNonFreeItem.VAT_AMT + diff;
                        firstNonFreeItem.NEW_NET_PRICE_EXCVAT = firstNonFreeItem.NET_PRICE_EXCVAT - diff;
                        if (Math.Abs(diff) > 0.1m)
                        {
                            vatErrorMessage += $"BOOK_NO: {firstNonFreeItem.BOOK_NO}, BILL_NO: {firstNonFreeItem.BILL_NO}<br>" +
                                        $"<span style='color: orange;'>มีค่า ADJUST_VAT = {diff:F2}</span><br>" +
                                        $"<span style='color: orange;'>ค่า ADJUST_VAT ไม่ควรมากกว่า 0.10 กรุณาตรวจสอบใหม่</span>"
;
                        }
                    }
                else
                    {
                        firstNonFreeItem.NEW_VAT_AMT = firstNonFreeItem.VAT_AMT;
                        firstNonFreeItem.NEW_NET_PRICE_EXCVAT = firstNonFreeItem.NET_PRICE_EXCVAT;
                    }

                    foreach (var item in group)
                    {
                        if (item != firstNonFreeItem)
                        {
                            item.NEW_NET_PRICE_EXCVAT = item.NET_PRICE_EXCVAT;
                            item.NEW_VAT_AMT = item.VAT_AMT;
                        }
                    }
                }
            }

            return allTempItems;
        }

        public void InsertOrderItems(List<ImportTempOrderItem> items)
        {
        
            foreach (var item in items)
            {
                var orderItem = new ImportOrderItem
                {
                    BOOK_NO = item.BOOK_NO,
                    BILL_NO = item.BILL_NO,
                    LINE_ITEM = item.LINE_ITEM,
                    QTY = item.QTY,
                    PRICE_BEF_DIS_INCVAT = item.PRICE_BEF_DIS_INCVAT,
                    PRICE_BEF_DIS_EXCVAT = item.PRICE_BEF_DIS_EXCVAT,
                    NET_PRICE_INCVAT = item.NET_PRICE_INCVAT,
                    NET_PRICE_EXCVAT = item.NET_PRICE_EXCVAT,
                    VAT_AMT = item.VAT_AMT,
                    ADJUST_VAT = item.ADJUST_VAT,
                    NEW_ADJUST_VAT = item.NEW_ADJUST_VAT,
                    NEW_VAT_AMT = item.NEW_VAT_AMT,
                    NEW_NET_PRICE_EXCVAT = item.NEW_NET_PRICE_EXCVAT,
                    ORD_DETAIL_ID = item.ORD_DETAIL_ID,
                    FLAG_DEL = "0"
                };

                _context.ImportOrderItem.Add(orderItem);
            }

            _context.SaveChanges();

    
            var ids = items.Select(x => x.ORDER_ITEM_ID).ToList();

    
            foreach (var id in ids)
            {
                var entity = new ImportTempOrderItem { ORDER_ITEM_ID = id };
                _context.ImportTempOrderItem.Attach(entity);
                _context.ImportTempOrderItem.Remove(entity);
            }

            _context.SaveChanges();
        }


        public List<SelectListItem> GetFairListForSave(DateTime start, DateTime end)
        {
            return _context.FairData
                .Where(f => f.FAIR_START_DATE <= end && f.FAIR_END_DATE >= start && f.FAIR_STATUS != "D")
                .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();
        }

    }
}
