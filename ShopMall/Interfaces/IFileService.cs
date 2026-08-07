namespace ShopMall.Interfaces
{
    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile imageFile, String[] allowedFileExtensions);
        void DeleteFile(String fileNameWithExtension);
    }
}
