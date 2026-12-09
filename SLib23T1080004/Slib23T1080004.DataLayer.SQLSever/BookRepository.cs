using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
namespace SLib23T1080004.DataLayer.SQLServer;

public class BookRepository : IBookRepository
{
    private readonly DbHelper _dbHelper;
    public BookRepository(DbHelper dbHelper) => _dbHelper = dbHelper;
    private const string FromSql = @" FROM dbo.Books b
        LEFT JOIN dbo.Publishers p ON p.PublisherId=b.PublisherId
        LEFT JOIN dbo.Languages l ON l.LanguageId=b.LanguageId ";
    private const string SelectSql = @"SELECT b.*, p.PublisherName, l.LanguageName,
        (SELECT STRING_AGG(CAST(a.AuthorName AS nvarchar(max)), N', ')
         FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId) AS AuthorNames,
        (SELECT STRING_AGG(CAST(c.CategoryName AS nvarchar(max)), N', ')
         FROM dbo.BookCategories bc JOIN dbo.Categories c ON c.CategoryId=bc.CategoryId WHERE bc.BookId=b.BookId) AS CategoryNames,
        (SELECT COUNT(1) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId) AS CopyCount,
        (SELECT COUNT(1) FROM dbo.BookCopies cp WHERE cp.BookId=b.BookId AND cp.CopyStatus='Available') AS AvailableCopyCount ";
    private const string FilterSql = @" WHERE (@Keyword IS NULL OR b.Title LIKE @Keyword ESCAPE '~' OR b.Subtitle LIKE @Keyword ESCAPE '~' OR b.ISBN LIKE @Keyword ESCAPE '~'
            OR EXISTS(SELECT 1 FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId AND a.AuthorName LIKE @Keyword ESCAPE '~'))
        AND (@PublisherId IS NULL OR b.PublisherId=@PublisherId) AND (@LanguageId IS NULL OR b.LanguageId=@LanguageId)
        AND (@IsActive IS NULL OR b.IsActive=@IsActive)
        AND (@AuthorId IS NULL OR EXISTS(SELECT 1 FROM dbo.BookAuthors ba WHERE ba.BookId=b.BookId AND ba.AuthorId=@AuthorId))
        AND (@CategoryId IS NULL OR EXISTS(SELECT 1 FROM dbo.BookCategories bc WHERE bc.BookId=b.BookId AND bc.CategoryId=@CategoryId)) ";
    private static object Parameters(BookSearchFilterDTO f) => new
    {
        Keyword = string.IsNullOrWhiteSpace(f.Keyword) ? null : "%" + f.Keyword.Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[") + "%",
        f.PublisherId,
        f.LanguageId,
        f.AuthorId,
        f.CategoryId,
        f.IsActive,
        f.PageSize,
        Offset = ((long)f.Page - 1) * f.PageSize
    };
    public async Task<int> CountAsync(BookSearchFilterDTO f)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1)" + FromSql + FilterSql, Parameters(f));
    }
    public async Task<IEnumerable<BookDTO>> SearchAsync(BookSearchFilterDTO f)
    {
        using var db = _dbHelper.GetConnection();
        return await db.QueryAsync<BookDTO>(SelectSql + FromSql + FilterSql + " ORDER BY b.BookId DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY", Parameters(f));
    }
    public async Task<BookDTO?> GetAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        using var results = await db.QueryMultipleAsync(SelectSql + FromSql + @" WHERE b.BookId=@Id;
            SELECT AuthorId FROM dbo.BookAuthors WHERE BookId=@Id ORDER BY AuthorOrder, AuthorId;
            SELECT CategoryId FROM dbo.BookCategories WHERE BookId=@Id ORDER BY CategoryId;", new
        {
            Id = id
        });
        var book = await results.ReadSingleOrDefaultAsync<BookDTO>();
        var authors = (await results.ReadAsync<int>()).ToArray();
        var categories = (await results.ReadAsync<int>()).ToArray();
        if (book != null)
        {
            book.AuthorIds = authors;
            book.CategoryIds = categories;
        }
        return book;
    }
    public async Task<bool> IsbnExistsAsync(string isbn, int excludedId = 0)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>(@"SELECT COUNT(1) FROM dbo.Books
            WHERE REPLACE(REPLACE(ISBN,'-',''),' ','')=@Isbn AND BookId<>@ExcludedId", new
        {
            Isbn = isbn,
            ExcludedId = excludedId
        }) > 0;
    }
    public async Task<int> AddAsync(BookDTO book)
    {
        using var db = _dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            var id = await db.ExecuteScalarAsync<int>(@"INSERT dbo.Books
                (ISBN,Title,Subtitle,PublisherId,LanguageId,PublicationYear,Edition,Description,PageCount,CoverImagePath,IsActive,CreatedAt,UpdatedAt)
                VALUES (@ISBN,@Title,@Subtitle,@PublisherId,@LanguageId,@PublicationYear,@Edition,@Description,@PageCount,@CoverImagePath,@IsActive,@CreatedAt,@UpdatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS int);", book, tx);
            await SaveLinks(db, tx, id, book.AuthorIds, book.CategoryIds);
            tx.Commit();
            return id;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547) { throw new InvalidOperationException("Không thể lưu sách: ISBN đã tồn tại hoặc dữ liệu liên quan không còn hợp lệ.", ex); }
    }
    public async Task<bool> UpdateAsync(BookDTO book)
    {
        using var db = _dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            var rows = await db.ExecuteAsync(@"UPDATE dbo.Books SET ISBN=@ISBN,Title=@Title,Subtitle=@Subtitle,
                PublisherId=@PublisherId,LanguageId=@LanguageId,PublicationYear=@PublicationYear,Edition=@Edition,
                Description=@Description,PageCount=@PageCount,CoverImagePath=@CoverImagePath,UpdatedAt=@UpdatedAt
                WHERE BookId=@BookId", book, tx);
            if (rows == 0)
                return false;
            await SaveLinks(db, tx, book.BookId, book.AuthorIds, book.CategoryIds);
            tx.Commit();
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547) { throw new InvalidOperationException("Không thể lưu sách: ISBN đã tồn tại hoặc dữ liệu liên quan không còn hợp lệ.", ex); }
    }
    private static async Task SaveLinks(IDbConnection db, IDbTransaction tx, int id, int[] authors, int[] categories)
    {
        // Giữ AuthorOrder/Contribution của các tác giả còn được chọn.
        await db.ExecuteAsync("DELETE dbo.BookAuthors WHERE BookId=@Id AND AuthorId NOT IN @Ids", new
        {
            Id = id,
            Ids = authors
        }, tx);
        foreach (var author in authors)
            await db.ExecuteAsync(@"IF NOT EXISTS(SELECT 1 FROM dbo.BookAuthors WHERE BookId=@Id AND AuthorId=@Author)
                INSERT dbo.BookAuthors(BookId,AuthorId,AuthorOrder,Contribution)
                VALUES(@Id,@Author,(SELECT COALESCE(MAX(AuthorOrder),0)+1 FROM dbo.BookAuthors WHERE BookId=@Id),NULL)", new
            {
                Id = id,
                Author = author
            }, tx);
        await db.ExecuteAsync("DELETE dbo.BookCategories WHERE BookId=@Id AND CategoryId NOT IN @Ids", new
        {
            Id = id,
            Ids = categories
        }, tx);
        foreach (var category in categories)
            await db.ExecuteAsync(@"IF NOT EXISTS(SELECT 1 FROM dbo.BookCategories WHERE BookId=@Id AND CategoryId=@Category)
                INSERT dbo.BookCategories(BookId,CategoryId) VALUES(@Id,@Category)", new
            {
                Id = id,
                Category = category
            }, tx);
    }
    public async Task<bool> SetActiveAsync(int id, bool active)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteAsync("UPDATE dbo.Books SET IsActive=@Active,UpdatedAt=GETDATE() WHERE BookId=@Id", new
        {
            Id = id,
            Active = active
        }) > 0;
    }
    public async Task<bool> InUsedAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        return await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.BookCopies WHERE BookId=@Id", new
        {
            Id = id
        }) > 0;
    }
    public async Task<bool> DeleteAsync(int id)
    {
        using var db = _dbHelper.GetConnection();
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        try
        {
            // Bản sao là dữ liệu nghiệp vụ; liên kết tác giả/thể loại được dọn cùng đầu sách.
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.Books WITH(UPDLOCK,HOLDLOCK) WHERE BookId=@Id", new
            {
                Id = id
            }, tx) == 0)
                return false;
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM dbo.BookCopies WHERE BookId=@Id", new
            {
                Id = id
            }, tx) > 0)
                return false;
            await db.ExecuteAsync("DELETE dbo.BookAuthors WHERE BookId=@Id; DELETE dbo.BookCategories WHERE BookId=@Id;", new
            {
                Id = id
            }, tx);
            var rows = await db.ExecuteAsync("DELETE dbo.Books WHERE BookId=@Id", new
            {
                Id = id
            }, tx);
            tx.Commit();
            return rows > 0;
        }
        catch (SqlException ex) when (ex.Number == 547) { throw new InvalidOperationException("Không thể xóa sách vì đã có bản sao hoặc dữ liệu nghiệp vụ liên quan.", ex); }
    }
}
