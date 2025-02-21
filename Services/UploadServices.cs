using FairControlManagement.Interfaces;

namespace FairControlManagement.Services
{
    public class UploadServices
    {
        private readonly IUploadRepository _repository;
        public UploadServices(IUploadRepository repository)
        {
                
            _repository = repository;
        }

        public void ImportFiles(List<IFormFile> files, string uploadsFolder, ref string errMsg)
        {
            //return _repository.ImportFiles (files, uploadsFolder, ref errMsg);
        }
    }
}
