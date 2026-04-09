using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.InkML;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Services
{
    public class FairPrintServices : IFairPrintServices
    {
        private readonly IFairPrintRepository _fairprintRepository;
        private readonly SapFairPrintService _sapFairPrintService;
        private readonly IShortageMatchingServices _shortageMatchingServices;
        private readonly LoadDataServices _loadDataServices;
        private readonly fairdatabaseContext _context;
        private readonly LogServices _logService;
        private readonly IWebHostEnvironment _env;
        public FairPrintServices(IFairPrintRepository repository,SapFairPrintService sapFairPrintService, LogServices logService, IWebHostEnvironment env, LoadDataServices loadDataServices, fairdatabaseContext context, IShortageMatchingServices shortageMatchingServices)
        {
            _fairprintRepository = repository;
            _sapFairPrintService = sapFairPrintService;
            _logService = logService;
            _env = env;
            _loadDataServices = loadDataServices;
            _context = context;
            _shortageMatchingServices = shortageMatchingServices;
        }

        private List<(int FairId, string BookNo)> ParseSelectedFairIds(string[] selectedFairId)
        {
            var selectedList = new List<(int FairId, string BookNo)>();

            foreach (var item in selectedFairId)
            {
                if (string.IsNullOrWhiteSpace(item)) continue;

                var parts = item.Split('|', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) continue;

                foreach (var segment in item.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var subParts = segment.Split('|');
                    if (subParts.Length == 2 && int.TryParse(subParts[0], out int fairId))
                    {
                        selectedList.Add((fairId, subParts[1].Trim()));
                    }
                    else if (int.TryParse(parts[0], out int fairId2))
                    {
                        selectedList.Add((fairId2, segment.Trim()));
                    }
                }
            }

            return selectedList;
        }

        public async Task<DownloadFairPrintResult> DownloadAndSaveAsync(
       string[] selectedFairIds, string empId, string ip, string url)
        {
            var parsed = ParseSelectedFairIds(selectedFairIds);
            var fairIds = parsed.Select(x => x.FairId).Distinct().ToList();
            var selectedBooks = parsed.Select(x => x.BookNo).Distinct().ToList();

            //หา SaleConsign ที่เปิดไว้
            var saleConsigns = await _fairprintRepository.GetSaleConsignByFairIdsAsync(fairIds);

            if (!saleConsigns.Any())
            {
                return DownloadFairPrintResult.Error("ไม่พบข้อมูล SaleConsign สำหรับ FairId ที่เลือก");
            }

            //username password
            var sapConfig = _sapFairPrintService.GetConfig();
            string password = await _sapFairPrintService.GetSapPasswordAsync();

            string error = string.Empty;


            // Call Webservices
            var sapResponse = _loadDataServices.GetDataFairPrint(sapConfig.Host, sapConfig.Username, password, saleConsigns.Select(x => x.SALES_NO).ToList(), saleConsigns, ref error);

            if (sapResponse == null || sapResponse.OrderHeaders == null || !sapResponse.OrderHeaders.Any() || sapResponse.OrderItems == null || !sapResponse.OrderItems.Any())
            {
                return DownloadFairPrintResult.Error("ไม่พบข้อมูลจาก BAPI");
            }


            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            await conn.OpenAsync();

            using var tran = conn.BeginTransaction();
            try
            {

                var headers = sapResponse.OrderHeaders.Select(h => new SalesConsignPrintHeader
                {
                    SALES_NO = h.SALES_NO,
                    DELIVERY_NO = h.DELIVERY_NO,
                    SALES_ORG = h.SALES_ORG,
                    DISTR_CHAN = h.DISTR_CHAN,
                    DIVISION = h.DIVISION,
                    SOLD_TO = h.SOLD_TO,
                    PO_NUMBER = h.PO_NUMBER,
                    DOC_DATE = DateTime.TryParse(h.DOC_DATE, out var dt) ? dt : (DateTime?)null,
                    TOT_REQ_QTY = (float)h.TOT_REQ_QTY,
                    TOT_NET_VALUE = (float)h.TOT_NET_VALUE,
                    TOT_VAT_VALUE = (float)h.TOT_VAT_VALUE,
                    MMTYPE = h.MMTYPE,
                    MOV_PR = (float)h.MOV_PR,
                    CREATE_ON = DateTime.Now,
                    CREATE_BY = empId,
                    FAIR_ID = int.TryParse(h.FAIR_ID, out var fairId) ? fairId : (int?)null,
                    TOT_DLV_QTY = 0f,
                    FAIR_NAME = h.FAIR_NAME,
                    TOT_ISSUE_QTY = (float)h.TOT_ISSUE_QTY,
                    TOT_BAL_QTY = (float)h.TOT_BAL_QTY,
                    TOT_PICKUP_QTY = (float)h.TOT_PICKUP_QTY,
                    FAIR_STM_CODE = h.FAIR_STM_CODE,
                }).ToList();



                var items = sapResponse.OrderItems.Select(i => new SalesConsignPrintItems
                {
                    SALES_NO = i.SALES_NO,
                    SALES_ITEM = int.TryParse(i.SALES_ITEM, out var itemNo) ? itemNo : 0,
                    DELIVERY_NO = i.DELIVERY_NO,
                    MATERIAL = i.MATERIAL,
                    REQ_QTY = i.REQ_QTY is decimal rq ? (float?)rq : null,
                    NET_PRICE = i.NET_PRICE is decimal np ? (float?)np : null,
                    NET_VALUE = i.NET_VALUE is decimal nv ? (float?)nv : null,
                    VAT_VALUE = i.VAT_VALUE is decimal vv ? (float?)vv : null,
                    MMTYPE = i.MMTYPE,
                    MOV_PR = i.MOV_PR is decimal mp ? (float?)mp : null,
                    PLANT = i.PLANT,
                    SHIP_POINT = i.SHIP_POINT,
                    STGE_LOC = i.STGE_LOC,
                    DLV_QTY = i.DLV_QTY is decimal dq ? (float?)dq : null,
                    SALES_UNIT = i.SALES_UNIT,
                    BASE_UOM = i.BASE_UOM,
                    PROFIT_CTR = i.PROFIT_CTR,
                    ACCT_ASSGT = i.ACCT_ASSGT,
                    CREATED_BY = i.CREATED_BY,
                    BUILDING = i.BUILDING,
                    FLOOR = i.FLOOR,
                    RETAIL_PRICE = i.RETAIL_PRICE is decimal rp ? (float?)rp : null,
                    RETAIL_PRICE_INCVAT = i.RETAIL_PRICE_INCVAT is decimal rpi ? (float?)rpi : null,
                    NETPRICE_INCVAT = i.NETPRICE_INCVAT is decimal npi ? (float?)npi : null,
                    MATERIAL_GROUP = i.MATKL,
                    STPRS = i.STPRS is decimal st ? (float?)st : null,
                    PICK_LOC = i.PICK_LOC,
                    ISSUE_QTY = i.ISSUE_QTY is decimal iq ? (float?)iq : null,
                    PICKUP_QTY = i.PICKUP_QTY is decimal puq ? (float?)puq : null,
                    BAL_QTY = i.BAL_QTY is decimal bq ? (float?)bq : null,
                    PRD_BUS = i.PRD_BUS,
                    PRD_BUS_DESC = i.PRD_BUS_DESC
                }).ToList();

                try
                {
                    await _fairprintRepository.InsertHeadersAsync(headers, empId, conn, tran);
                    await _fairprintRepository.InsertItemsAsync(items, conn, tran);

                    await tran.CommitAsync();
                }
                catch (Exception ex)
                {
                    await tran.RollbackAsync();
                    return DownloadFairPrintResult.Error("เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล: " + ex.Message);
                }

                var check = await _shortageMatchingServices
                    .MatchingAndShortageCheckAsync(selectedBooks, fairIds, empId, conn, tran);

                if (check.HasError)
                {
                    await _fairprintRepository.DeleteFairPrintDataByFairIdsAsync(fairIds, conn, tran);

                    if (check.ErrorType == "SUM_ERROR")
                    {
                        //ลบไฟล์
                        foreach (var file in check.GeneratedFilePathsTemp.Concat(check.GeneratedFilePathsTax))
                        {
                            file.Stream?.Dispose();
                            if (!string.IsNullOrEmpty(file.FileName) && File.Exists(file.FileName))
                                File.Delete(file.FileName);
                        }

                     
                        return new DownloadFairPrintResult
                        {
                            IsSuccess = false,
                            IsMessageError = true,
                            ErrorType = "SUM_ERROR",
                            ErrorMessage = check.ErrorMessage
                        };

                    }


                    if (check.ErrorType == "SALE_ERROR")
                    {
                        return DownloadFairPrintResult.ErrorWithTable(
                            check.ErrorTableHtml,
                            check.OrderDetails.FirstOrDefault()?.FAIR_STATEMENT_CODE ?? "FAIR"
                        );
                    }
                }

                await _fairprintRepository.SaveDownloadTextAsync(check.UpdatedOrderDetails,fairIds,empId,check.TotalQtyAll,check.TotalNetPriceExcvatAll,check.TotalNetPriceIncvatAll,check.TotalVatAll,conn,tran);

                return new DownloadFairPrintResult
                {
                    IsSuccess = true,
                    UpdatedOrderDetails = check.UpdatedOrderDetails,
                    GeneratedFilePathsTemp = check.GeneratedFilePathsTemp,
                    GeneratedFilePathsTax = check.GeneratedFilePathsTax,
                    SummaryFilePaths = check.SummaryFilePaths,
                    FairsIds = fairIds
                };

            }
            catch (Exception ex)
            {
                await tran.RollbackAsync();
                return DownloadFairPrintResult.Error(ex.Message);
            }
        }

        public string GenerateDownloadLogJson(List<dynamic> updatedOrderDetails)
        {
            
            var groupedByBill = updatedOrderDetails
                .GroupBy(o => new { BillDate = o.BILL_DATE?.Date });

            var logDetails = groupedByBill.Select(group => new
            {
                BOOKNO = group.Select(o => o.BOOK_NO)
                              .Distinct()
                              .Where(b => !string.IsNullOrWhiteSpace(b))
                              .ToList(),
                BILL_DATE = group.Key.BillDate?.ToString("yyyy-MM-dd")
            }).ToList();

            return System.Text.Json.JsonSerializer.Serialize(logDetails);
        }


        public async Task LogDownloadAsync(List<dynamic> updatedOrderDetails, List<int> fairsIds, string empId, string url, string ip)
        {
            string logJson = GenerateDownloadLogJson(updatedOrderDetails);
            string fairsLog = string.Join(",", fairsIds.Distinct());

            await _logService.SaveLog("DOWNLOAD",$"DOWNLOAD FAIR ID : {fairsLog} DETAIL: {logJson}","ดาวน์โหลดข้อมูลสำเร็จ",empId,url,ip);
        }
    }
}