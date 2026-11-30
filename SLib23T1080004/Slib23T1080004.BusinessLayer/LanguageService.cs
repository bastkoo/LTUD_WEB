using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class LanguageService
    {
        public const int ShortNameMaxLength = 100;
        public const int LanguageCodeMaxLength = 10;

        private readonly ILanguageRepository _languageRepository;

        public LanguageService(ILanguageRepository languageRepository)
        {
            _languageRepository = languageRepository
                ?? throw new Exception("LanguageRepository không được null.");
        }

        public async Task<IEnumerable<Language>> ListAsync()
        {
            var languages = await _languageRepository.ListAsync();

            if (languages == null)
                throw new Exception("Không thể lấy danh sách ngôn ngữ.");

            return languages;
        }

        public async Task<Language?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ phải lớn hơn 0.");

            return await _languageRepository.GetAsync(id);
        }

        public async Task<int> AddAsync(Language language)
        {
            ValidateLanguage(language);
            await ValidateUniqueCodeAsync(language);


            var id = await _languageRepository.AddAsync(language);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        public async Task<bool> UpdateAsync(Language language)
        {
            ValidateLanguage(language);
            await ValidateUniqueCodeAsync(language, isUpdate: true);

            if (language.LanguageId <= 0)
                throw new Exception("Mã ngôn ngữ phải lớn hơn 0.");

            var existing = await _languageRepository.GetAsync(language.LanguageId);
            if (existing == null)
                throw new Exception("Ngôn ngữ không tồn tại.");



            if (!await _languageRepository.UpdateAsync(language))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ phải lớn hơn 0.");

            var language = await _languageRepository.GetAsync(id);
            if (language == null)
                throw new Exception("Ngôn ngữ không tồn tại.");

            if (await _languageRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa ngôn ngữ vì đang được sử dụng.");

            if (!await _languageRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ phải lớn hơn 0.");

            return await _languageRepository.InUsedAsync(id);
        }

        private async Task ValidateUniqueCodeAsync(Language language, bool isUpdate = false)
        {
            var items = await _languageRepository.ListAsync();
            if (items.Any(item => (!isUpdate || item.LanguageId != language.LanguageId) &&
                string.Equals(item.LanguageCode?.Trim(), language.LanguageCode, StringComparison.OrdinalIgnoreCase)))
                throw new System.ComponentModel.DataAnnotations.ValidationException("Mã ngôn ngữ đã tồn tại.");
        }

        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(Language? language)
        {
            var errors = new List<ValidationResult>();
            if (language == null)
            {
                errors.Add(new ValidationResult("Thông tin ngôn ngữ không được để trống.", new[] { string.Empty }));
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


            language.LanguageName = language.LanguageName?.Trim() ?? string.Empty;
            language.LanguageCode = language.LanguageCode?.Trim() ?? string.Empty;
            Required(language.LanguageName, nameof(Language.LanguageName), "Tên ngôn ngữ");
            Required(language.LanguageCode, nameof(Language.LanguageCode), "Mã ngôn ngữ");
            Text(language.LanguageName, nameof(Language.LanguageName), "Tên ngôn ngữ", ShortNameMaxLength);
            Text(language.LanguageCode, nameof(Language.LanguageCode), "Mã ngôn ngữ", LanguageCodeMaxLength);
            if (language.LanguageCode.Length > 0 &&
                !Regex.IsMatch(language.LanguageCode, @"\A[A-Za-z]{2,3}(?:-[A-Za-z0-9]{2,8})*\z"))
                Error(nameof(Language.LanguageCode), "Mã ngôn ngữ phải có 2–3 chữ cái, có thể kèm mã vùng sau dấu gạch ngang (ví dụ: VI, EN, en-US).");

            return errors;
        }

        private void ValidateLanguage(Language language)
        {
            var errors = ValidateInput(language);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

    }
}
