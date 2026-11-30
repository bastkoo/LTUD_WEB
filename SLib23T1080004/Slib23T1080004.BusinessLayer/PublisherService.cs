using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class PublisherService
    {
        public const int NameMaxLength = 200;
        public const int AddressMaxLength = 500;
        public const int PhoneMaxLength = 30;
        public const int EmailMaxLength = 254;
        public const int WebsiteMaxLength = 2048;

        private readonly IPublisherRepository _publisherRepository;

        public PublisherService(IPublisherRepository publisherRepository)
        {
            _publisherRepository = publisherRepository
                ?? throw new Exception("PublisherRepository không được null.");
        }

        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            var publishers = await _publisherRepository.ListAsync();

            if (publishers == null)
                throw new Exception("Không thể lấy danh sách nhà xuất bản.");

            return publishers;
        }

        public async Task<Publisher?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản phải lớn hơn 0.");

            return await _publisherRepository.GetAsync(id);
        }

        public async Task<int> AddAsync(Publisher publisher)
        {
            ValidatePublisher(publisher);



            var id = await _publisherRepository.AddAsync(publisher);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        public async Task<bool> UpdateAsync(Publisher publisher)
        {
            ValidatePublisher(publisher);

            if (publisher.PublisherId <= 0)
                throw new Exception("Mã nhà xuất bản phải lớn hơn 0.");

            var existing = await _publisherRepository.GetAsync(publisher.PublisherId);
            if (existing == null)
                throw new Exception("Nhà xuất bản không tồn tại.");




            if (!await _publisherRepository.UpdateAsync(publisher))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản phải lớn hơn 0.");

            var publisher = await _publisherRepository.GetAsync(id);
            if (publisher == null)
                throw new Exception("Nhà xuất bản không tồn tại.");

            if (await _publisherRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa nhà xuất bản vì đang được sử dụng.");

            if (!await _publisherRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản phải lớn hơn 0.");

            return await _publisherRepository.InUsedAsync(id);
        }

        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(Publisher? publisher)
        {
            var errors = new List<ValidationResult>();
            if (publisher == null)
            {
                errors.Add(new ValidationResult("Thông tin nhà xuất bản không được để trống.", new[] { string.Empty }));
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


            publisher.PublisherName = publisher.PublisherName?.Trim() ?? string.Empty;
            publisher.Address = Clean(publisher.Address);
            publisher.Phone = Clean(publisher.Phone);
            publisher.Email = Clean(publisher.Email);
            publisher.Website = Clean(publisher.Website);
            Required(publisher.PublisherName, nameof(Publisher.PublisherName), "Tên nhà xuất bản");
            Text(publisher.PublisherName, nameof(Publisher.PublisherName), "Tên nhà xuất bản", NameMaxLength);
            Text(publisher.Address, nameof(Publisher.Address), "Địa chỉ", AddressMaxLength);
            Text(publisher.Phone, nameof(Publisher.Phone), "Số điện thoại", PhoneMaxLength);
            Text(publisher.Email, nameof(Publisher.Email), "Email", EmailMaxLength);
            Text(publisher.Website, nameof(Publisher.Website), "Website", WebsiteMaxLength);
            if (publisher.Email != null && !new EmailAddressAttribute().IsValid(publisher.Email))
                Error(nameof(Publisher.Email), "Email không đúng định dạng.");
            if (publisher.Phone != null &&
                (!Regex.IsMatch(publisher.Phone, @"\A\+?[0-9 ().-]+\z") ||
                 publisher.Phone.Count(char.IsAsciiDigit) < 7 || publisher.Phone.Count(char.IsAsciiDigit) > 15))
                Error(nameof(Publisher.Phone), "Số điện thoại phải có từ 7 đến 15 chữ số, có thể kèm dấu + ở đầu, khoảng trắng, dấu chấm, gạch ngang hoặc ngoặc.");
            if (publisher.Website != null &&
                (!Uri.TryCreate(publisher.Website, UriKind.Absolute, out var website) ||
                 (website.Scheme != Uri.UriSchemeHttp && website.Scheme != Uri.UriSchemeHttps) ||
                 string.IsNullOrWhiteSpace(website.Host)))
                Error(nameof(Publisher.Website), "Website phải là địa chỉ http:// hoặc https:// hợp lệ.");

            return errors;
        }

        private void ValidatePublisher(Publisher publisher)
        {
            var errors = ValidateInput(publisher);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    }
}
