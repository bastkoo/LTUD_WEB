using SLib23T1080004.Models.DTOs;
namespace SLib23T1080004.DataLayer.Interfaces;
public interface IBookRepository
{
    Task<int> CountAsync(BookSearchFilterDTO filter);
    Task<IEnumerable<BookDTO>> SearchAsync(BookSearchFilterDTO filter);
    Task<BookDTO?> GetAsync(int id);
    Task<bool> IsbnExistsAsync(string isbn, int excludedId = 0);
    Task<int> AddAsync(BookDTO book);
    Task<bool> UpdateAsync(BookDTO book);
    Task<bool> SetActiveAsync(int id, bool active);
    Task<bool> DeleteAsync(int id);
    Task<bool> InUsedAsync(int id);
}
