using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public class ImportSaveServices : IImportSaveServices
    {
        private readonly IImportSaveRepository _importsaveRepository;
        private readonly IMasterDataServices _masterDataServices;
        private readonly LogServices _logService;
        private readonly IWebHostEnvironment _env;
        public ImportSaveServices(IMasterDataServices masterDataServices, LogServices logService, IWebHostEnvironment env, IImportSaveRepository importsaveRepository)
        {
            _masterDataServices = masterDataServices;
            _logService = logService;
            _env = env;
            _importsaveRepository = importsaveRepository;
        }


        public async Task<ImportSaveResult> SaveImportData(string empId, string url, string ip)
        {
            using var tran = _importsaveRepository.BeginTransaction();

            try
            {

                var tempFiles = _importsaveRepository.GetTempFiles();
                var tempTotal = _importsaveRepository.GetTempTotalFiles();
                var tempOrder = _importsaveRepository.GetTempOrderFiles();
                var tempTax = _importsaveRepository.GetTempTaxFiles();

                int tempFilesCount = tempFiles.Count;
                int tempTotalCount = tempTotal.Count;
                int tempOrderCount = tempOrder.Count;
                int tempTaxCount = tempTax.Count;

                if (!tempFiles.Any() && !tempTotal.Any() && !tempOrder.Any() && !tempTax.Any())
                {
                    return new ImportSaveResult
                    {
                        WarningMessage = "No data available to save",
                        ShowWarningModal = true
                    };
                }


                int uploadBefore = _importsaveRepository.CountUploadsFile();
                int totalBefore = _importsaveRepository.CountTotalFile();
                int orderBefore = _importsaveRepository.CountOrderFile();
                int taxBefore = _importsaveRepository.CountTaxFile();



                _importsaveRepository.InsertUploadsFile();
                _importsaveRepository.InsertTotalFiles();
                _importsaveRepository.InsertOrderFiles();
                _importsaveRepository.InsertTaxFiles();


                _importsaveRepository.DeleteTempFiles();
                _importsaveRepository.DeleteTempTotalFiles();
                _importsaveRepository.DeleteTempOrderFiles();
                _importsaveRepository.DeleteTempTaxFiles();


                int uploadAfter = _importsaveRepository.CountUploadsFile();
                int totalAfter = _importsaveRepository.CountTotalFile();
                int orderAfter = _importsaveRepository.CountOrderFile();
                int taxAfter = _importsaveRepository.CountTaxFile();

     
                int insertedUpload = uploadAfter - uploadBefore;
                int insertedTotal = totalAfter - totalBefore;
                int insertedOrder = orderAfter - orderBefore;
                int insertedTax = taxAfter - taxBefore;

                bool hasMismatch =
                     insertedUpload != tempFilesCount ||
                     insertedTotal != tempTotalCount ||
                     insertedOrder != tempOrderCount ||
                     insertedTax != tempTaxCount;

                if (hasMismatch)
                {
                    string mismatchSummary = "";

                    if (insertedUpload != tempFilesCount)
                        mismatchSummary += "<p style='color:red;font-size:18px;'>❌ จำนวนแถว FCM_TEMPFILES ไม่ตรงกับ FCM_FILES</p>";

                    if (insertedTotal != tempTotalCount)
                        mismatchSummary += "<p style='color:red;font-size:18px;'>❌ จำนวนแถว ORDER_HEAD_TEMP ไม่ตรงกับ ORDER_HEAD</p>";

                    if (insertedOrder != tempOrderCount)
                        mismatchSummary += "<p style='color:red;font-size:18px;'>❌ จำนวนแถว ORDER_DETAIL_TEMP ไม่ตรงกับ ORDER_DETAIL</p>";

                    if (insertedTax != tempTaxCount)
                        mismatchSummary += "<p style='color:red;font-size:18px;'>❌ จำนวนแถว ORDER_TAX_TEMP ไม่ตรงกับ ORDER_TAX</p>";

                    if (!string.IsNullOrEmpty(mismatchSummary))
                    {
                        mismatchSummary += "<p style='color:red;font-size:18px;font-weight:bold;'>‼️ ไม่สามารถบันทึกข้อมูลได้ กรุณาตรวจสอบอีกครั้ง</p>";

                        string message = $@"
                            <strong style='font-size:22px;'>Record TempFiles:</strong>
                            <p>FCM_TEMPFILES: {tempFilesCount}</p>
                            <p>ORDER_HEAD_TEMP: {tempTotalCount}</p>
                            <p>ORDER_DETAIL_TEMP: {tempOrderCount}</p>
                            <p>ORDER_TAX_TEMP: {tempTaxCount}</p>

                            <strong style='font-size:22px;'>Record Files:</strong>
                            <p>FCM_FILES: {insertedUpload}</p>
                            <p>ORDER_HEAD: {insertedTotal}</p>
                            <p>ORDER_DETAIL: {insertedOrder}</p>
                            <p>ORDER_TAX: {insertedTax}</p>

                            {mismatchSummary}
                            ";

                        tran.Rollback();

                        return new ImportSaveResult
                        {
                            HasMisMatch = true,
                            TempWarningMessage = message,
                            TempShowUploadButton = true
                        };
                    }
                }

                var tempOrderItems = _importsaveRepository.SplitQtyAndCalculateVAT(tempOrder, out string vatErrorMessage);

                _importsaveRepository.InsertOrderItems(tempOrderItems);

                tran.Commit();



                string[] uploadFolders = { "TWC", "SRP" };

                foreach (var folder in uploadFolders)
                {
                    string path = Path.Combine(_env.WebRootPath, "uploads", folder);

                    if (Directory.Exists(path))
                    {
                        foreach (var file in Directory.GetFiles(path))
                        {
                            if (tempFiles.Any(f => f.FILE_NAME == Path.GetFileName(file)))
                                File.Delete(file);
                        }
                    }
                }


                await _logService.SaveLog(
                    "SAVE",
                    $"SAVE FILES: {string.Join(", ", tempFiles.Select(f => f.FILE_NAME))}",
                    "บันทึกข้อมูลสำเร็จ",
                    empId,
                    url,
                    ip
                );


                DateTime start = DateTime.Now.AddMonths(-1);
                DateTime end = DateTime.Now;

                var fairs = _importsaveRepository.GetFairListForSave(start, end);


                string warningMessage = "";

                if (!string.IsNullOrEmpty(vatErrorMessage))
                    warningMessage += $"<div style='margin-top:10px;font-size:16px;'>{vatErrorMessage}</div>";


                return new ImportSaveResult
                {
                    WarningMessage = warningMessage,
                    ShowWarningModal = !string.IsNullOrEmpty(warningMessage),
                    ShowUploadButton = true,
                    FairList = fairs,
                    ResponseData = new UploadFairData
                    {
                        selectFairItems = fairs,

                        TempFilesCountBefore = tempFilesCount,
                        TempFilesCountAfter = insertedUpload,

                        TempTotalFilesCountBefore = tempTotalCount,
                        TempTotalFilesCountAfter = insertedTotal,

                        TempOrderFilesCountBefore = tempOrderCount,
                        TempOrderFilesCountAfter = insertedOrder,

                        TempTaxFilesCountBefore = tempTaxCount,
                        TempTaxFilesCountAfter = insertedTax,

                        SaveSuccessMessage = "Save Success!"
                    }
                };
            }
            catch (Exception ex)
            {
                tran.Rollback();

                return new ImportSaveResult
                {
                    WarningMessage = ex.Message,
                    ShowWarningModal = true
                };
            }
        }

    

    }
}