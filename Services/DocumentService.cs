using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Routing.Constraints;
using Microsoft.EntityFrameworkCore;
using System;

namespace FairControlManagement.Services
{
    public class DocumentService : IDocumentService
    {
        private readonly IDocumentRepository _documentRepository;

        public DocumentService(IDocumentRepository documentRepository)
        {
            _documentRepository = documentRepository;

        }

        public async Task<List<BookDataDetail>> GetBookDataDetailByDatalId(int dataId)
        {
            return await _documentRepository.GetBookDataDetailsByDataId(dataId);
        }

        public async Task<List<BookDataHeader>> GetBookDataHeader(string bookId, string dateStart, string dateEnd)
        {
            return await _documentRepository.GetBookDataHeaderList(bookId, dateStart, dateEnd);
        }

        public async Task<List<BookDataHeader>> GetBookDataHeaderByDataId(int dataId)
        {
            return await _documentRepository.GetBookDataHeaderByDataId(dataId);
        }

        public async Task<string> UploadDocumentAsync(IFormFile file)
        {
            try
            {
                if (file == null || file.Length == 0)
                {
                    return "File is empty";
                }

                string fileNamae = file.FileName;

                //extract data from pdf
                string filePath = await _documentRepository.UploadToFtpAsync(file);
                dynamic? obj = await _documentRepository.ExtractDataFromPDF(filePath);
                if (obj != null)
                {
                    //get book Id and data date
                    string bookId = obj.book_id;
                    string data_date = obj.data_date;
                    //Check Exist
                    List<BookDataHeader> header = await _documentRepository.GetBookDataHeaderList(bookId, data_date, data_date);
                    if (header != null)
                    {
                        if (header.Count > 0)
                        {
                            //data is exist
                            return $"Cannot Upload : Data is Exist";
                        }
                        else
                        {
                            return await _documentRepository.SavePDFToDatabase(filePath);
                        }
                    }
                    else return await _documentRepository.SavePDFToDatabase(filePath);
                }
                else return "No Data in PDF file";
               

            }
            catch (Exception ex)
            {
                return $"Error from upload document: {ex.Message}";
            }


        }
    }
}
