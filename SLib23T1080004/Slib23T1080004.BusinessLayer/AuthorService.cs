using System.ComponentModel.DataAnnotations;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class AuthorService
    {
        public const int NameMaxLength = 200;
        public const int BiographyMaxLength = 5000;

        private readonly IAuthorRepository _authorRepository;

        // Constructor nhận IAuthorRepository
        public AuthorService(IAuthorRepository authorRepository)
        {
            _authorRepository = authorRepository
                ?? throw new Exception("AuthorRepository không được null.");
        }

        // Lấy danh sách tác giả
        public async Task<IEnumerable<Author>> ListAsync()
        {
            var authors = await _authorRepository.ListAsync();

            if (authors == null)
                throw new Exception("Không thể lấy danh sách tác giả.");

            return authors;
        }

        // Lấy tác giả theo mã
        public async Task<Author?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã tác giả phải lớn hơn 0.");

            return await _authorRepository.GetAsync(id);
        }

        // Thêm tác giả
        public async Task<int> AddAsync(Author author)
        {
            ValidateAuthor(author);
            var id = await _authorRepository.AddAsync(author);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        // Cập nhật tác giả
        public async Task<bool> UpdateAsync(Author author)
        {
            ValidateAuthor(author);

            if (author.AuthorId <= 0)
                throw new Exception("Mã tác giả phải lớn hơn 0.");

            var existingAuthor =
                await _authorRepository.GetAsync(author.AuthorId);

            if (existingAuthor == null)
                throw new Exception("Tác giả không tồn tại.");
            if (!await _authorRepository.UpdateAsync(author))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        // Xóa tác giả
        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id), "Mã tác giả phải lớn hơn 0.");


            var author = await _authorRepository.GetAsync(id);

            if (author == null)
                throw new Exception("Tác giả không tồn tại.");

            // Kiểm tra tác giả có đang được sử dụng hay không
            bool inUsed = await _authorRepository.InUsedAsync(id);

            if (inUsed)
                throw new Exception(
                    "Không thể xóa tác giả vì đang được sử dụng.");

            if (!await _authorRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }
        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentOutOfRangeException(nameof(id), "Mã tác giả phải lớn hơn 0.");

            return await _authorRepository.InUsedAsync(id);
        }
        // Kiểm tra dữ liệu đầu vào
        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(Author? author)
        {
            var errors = new List<ValidationResult>();
            if (author == null)
            {
                errors.Add(new ValidationResult("Thông tin tác giả không được để trống.", new[] { string.Empty }));
                return errors;
            }
            void Error(string field, string message) => errors.Add(new ValidationResult(message, new[] { field }));
            void Required(string? value, string field, string label)
            {
                if (string.IsNullOrWhiteSpace(value)) Error(field, $"{label} không được để trống.");
            }
            void Text(string? value, string field, string label, int maxLength, bool multiline = false)
            {
                if (value == null) return;
                if (value.Length > maxLength) Error(field, $"{label} không được vượt quá {maxLength} ký tự.");
                if (value.Any(c => char.IsControl(c) && !(multiline && (c == '\r' || c == '\n' || c == '\t'))))
                    Error(field, $"{label} chứa ký tự điều khiển không hợp lệ.");
            }


            author.AuthorName = author.AuthorName?.Trim() ?? string.Empty;
            author.Biography = Clean(author.Biography);
            Required(author.AuthorName, nameof(Author.AuthorName), "Tên tác giả");
            Text(author.AuthorName, nameof(Author.AuthorName), "Tên tác giả", NameMaxLength);
            Text(author.Biography, nameof(Author.Biography), "Tiểu sử", BiographyMaxLength, multiline: true);
            var today = DateOnly.FromDateTime(DateTime.Today);
            if (author.BirthDate > today) Error(nameof(Author.BirthDate), "Ngày sinh không được ở tương lai.");
            if (author.DeathDate > today) Error(nameof(Author.DeathDate), "Ngày mất không được ở tương lai.");
            if (author.BirthDate.HasValue && author.DeathDate.HasValue && author.DeathDate <= author.BirthDate)
                Error(nameof(Author.DeathDate), "Ngày mất phải sau ngày sinh.");

            return errors;
        }

        private void ValidateAuthor(Author author)
        {
            var errors = ValidateInput(author);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    }
}
