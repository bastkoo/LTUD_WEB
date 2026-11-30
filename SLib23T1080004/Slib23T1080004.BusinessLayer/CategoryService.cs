using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class CategoryService
    {
        public const int ShortNameMaxLength = 100;
        public const int DescriptionMaxLength = 2000;

        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository
                ?? throw new Exception("CategoryRepository không được null.");
        }

        public async Task<IEnumerable<Category>> ListAsync()
        {
            var categories = await _categoryRepository.ListAsync();

            if (categories == null)
                throw new Exception("Không thể lấy danh sách thể loại.");

            return categories;
        }

        public async Task<Category?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại phải lớn hơn 0.");

            return await _categoryRepository.GetAsync(id);
        }

        public async Task<int> AddAsync(Category category)
        {
            ValidateCategory(category);
            await ValidateParentAsync(category);

            var id = await _categoryRepository.AddAsync(category);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        public async Task<bool> UpdateAsync(Category category)
        {
            ValidateCategory(category);
            await ValidateParentAsync(category);

            if (category.CategoryId <= 0)
                throw new Exception("Mã thể loại phải lớn hơn 0.");

            var existing = await _categoryRepository.GetAsync(category.CategoryId);
            if (existing == null)
                throw new Exception("Thể loại không tồn tại.");

            if (!await _categoryRepository.UpdateAsync(category))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại phải lớn hơn 0.");

            var category = await _categoryRepository.GetAsync(id);
            if (category == null)
                throw new Exception("Thể loại không tồn tại.");

            if (await _categoryRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa thể loại vì đang được sử dụng.");

            if (!await _categoryRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại phải lớn hơn 0.");

            return await _categoryRepository.InUsedAsync(id);
        }

        private async Task ValidateParentAsync(Category category)
        {
            var visited = new HashSet<int>();
            var parentId = category.ParentCategoryId;
            while (parentId.HasValue)
            {
                if ((category.CategoryId > 0 && parentId.Value == category.CategoryId) || !visited.Add(parentId.Value))
                    throw new System.ComponentModel.DataAnnotations.ValidationException("Thể loại cha tạo thành vòng lặp phân cấp.");
                var parent = await _categoryRepository.GetAsync(parentId.Value);
                if (parent == null)
                    throw new System.ComponentModel.DataAnnotations.ValidationException("Thể loại cha không tồn tại.");
                parentId = parent.ParentCategoryId;
            }
        }

        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(Category? category)
        {
            var errors = new List<ValidationResult>();
            if (category == null)
            {
                errors.Add(new ValidationResult("Thông tin thể loại không được để trống.", new[] { string.Empty }));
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


            category.CategoryName = category.CategoryName?.Trim() ?? string.Empty;
            category.Description = Clean(category.Description);
            Required(category.CategoryName, nameof(Category.CategoryName), "Tên thể loại");
            Text(category.CategoryName, nameof(Category.CategoryName), "Tên thể loại", ShortNameMaxLength);
            Text(category.Description, nameof(Category.Description), "Mô tả", DescriptionMaxLength, multiline: true);
            if (category.ParentCategoryId <= 0)
                Error(nameof(Category.ParentCategoryId), "Mã thể loại cha phải lớn hơn 0.");
            if (category.CategoryId > 0 && category.ParentCategoryId == category.CategoryId)
                Error(nameof(Category.ParentCategoryId), "Thể loại không thể là cha của chính nó.");

            return errors;
        }

        private void ValidateCategory(Category category)
        {
            var errors = ValidateInput(category);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    }
}
