namespace FairControlManagement.Interfaces
{
    public interface IUploadRepository
    {
        void ImportFiles(List<IFormFile> files, string uploadsFolder, ref string errMsg);
    }
}
