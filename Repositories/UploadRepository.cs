using FairControlManagement.Controllers;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;

namespace FairControlManagement.Repositories
{
    public class UploadRepository : IUploadRepository
    {
        private readonly ILogger<IndexController> _logger;
        private readonly fairdatabaseContext _context;

        public UploadRepository(ILogger<IndexController> logger, fairdatabaseContext context)
        {
            _logger = logger;
            _context = context;
        }
        public void ImportFiles(List<IFormFile> files, string uploadsFolder, ref string errMsg)
        {
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    List<ImportFile> importedFiles = new List<ImportFile>();
                    List<string> invalidFiles = new List<string>();
                    Dictionary<string, HashSet<string>> bookIdFiles = new Dictionary<string, HashSet<string>>();
                    string[] allowedExtensions = { ".fo", ".txt" };
                    string pattern = @"^(TOTAL|TAX|ORDER)(\d+)\.";

                    var existingFileNames = _context.ImportFiles.Select(f => f.FILE_NAME).ToList();

                    foreach (var file in files)
                    {
                        string fileName = Path.GetFileName(file.FileName);
                        string fileExtension = Path.GetExtension(fileName).ToLower();
                        bool isValidName = System.Text.RegularExpressions.Regex.IsMatch(fileName, pattern);
                        string filePath = Path.Combine(uploadsFolder, fileName);

                        // ตรวจสอบว่าไฟล์มีรูปแบบที่ถูกต้องหรือไม่
                        if (!allowedExtensions.Contains(fileExtension) || !isValidName)
                        {
                            invalidFiles.Add(fileName); // ไฟล์ไม่ตรงตามเงื่อนไข
                        }
                        else if (existingFileNames.Contains(fileName) || System.IO.File.Exists(filePath))
                        {
                            invalidFiles.Add(fileName + " ❌ (ไฟล์นี้เคยอัปโหลดแล้ว)");
                        }
                        else
                        {
                            // นำข้อมูล BookID และ FileType มาจัดการ
                            var match = System.Text.RegularExpressions.Regex.Match(fileName, pattern);
                            if (match.Success)
                            {
                                string fileType = match.Groups[1].Value; // TOTAL, TAX, ORDER
                                string bookId = match.Groups[2].Value;

                                if (!bookIdFiles.ContainsKey(bookId))
                                {
                                    bookIdFiles[bookId] = new HashSet<string>();
                                }

                                bookIdFiles[bookId].Add(fileType);
                            }

                            // บันทึกไฟล์ที่ถูกต้อง
                            importedFiles.Add(new ImportFile
                            {
                                FILE_NAME = fileName,
                                CREATED_BY = "96127",
                                FILE_STATUS = "U",
                                FILE_PATH = "/uploads/" + fileName
                            });
                        }
                    }

                    // ตรวจสอบว่ามี BookID ที่ขาดไฟล์หรือไม่
                    List<string> missingFiles = new List<string>();
                    foreach (var bookId in bookIdFiles.Keys)
                    {
                        if (!bookIdFiles[bookId].SetEquals(new HashSet<string> { "TOTAL", "TAX", "ORDER" }))
                        {
                            missingFiles.Add($"BookID {bookId} ขาดไฟล์บางประเภท");
                        }
                    }

                    if (missingFiles.Count > 0)
                    {
                        errMsg = "missing file > 0";
                    }

                    // อัปโหลดไฟล์ที่ถูกต้อง
                    foreach (var file in files)
                    {
                        string filePath = Path.Combine(uploadsFolder, file.FileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            file.CopyTo(stream);
                        }
                    }

                    // บันทึกไฟล์ที่อัปโหลดลงฐานข้อมูล
                    _context.ImportFiles.AddRange(importedFiles);
                    _context.SaveChanges();
                    transaction.Commit();



                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                    transaction.Rollback();
                    _logger.LogError(ex, "Error while uploading file.");

                    // return Json(new { success = false, message = "❌ เกิดข้อผิดพลาดในการอัปโหลดไฟล์! กรุณาลองใหม่" });
                }
            }

        }
    }

}
