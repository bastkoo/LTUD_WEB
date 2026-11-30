using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class LocationService
    {
        public const int NameMaxLength = 200;
        public const int DescriptionMaxLength = 2000;
        public const int LocationCodeMaxLength = 50;
        public const int LocationPartMaxLength = 50;

        private readonly ILocationRepository _locationRepository;

        public LocationService(ILocationRepository locationRepository)
        {
            _locationRepository = locationRepository
                ?? throw new Exception("LocationRepository không được null.");
        }

        public async Task<IEnumerable<Location>> ListAsync()
        {
            var locations = await _locationRepository.ListAsync();

            if (locations == null)
                throw new Exception("Không thể lấy danh sách vị trí.");

            return locations;
        }

        public async Task<Location?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí phải lớn hơn 0.");

            return await _locationRepository.GetAsync(id);
        }

        public async Task<int> AddAsync(Location location)
        {
            ValidateLocation(location);
            await ValidateUniqueCodeAsync(location);


            var id = await _locationRepository.AddAsync(location);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        public async Task<bool> UpdateAsync(Location location)
        {
            ValidateLocation(location);
            await ValidateUniqueCodeAsync(location, isUpdate: true);

            if (location.LocationId <= 0)
                throw new Exception("Mã vị trí phải lớn hơn 0.");

            var existing = await _locationRepository.GetAsync(location.LocationId);
            if (existing == null)
                throw new Exception("Vị trí không tồn tại.");



            if (!await _locationRepository.UpdateAsync(location))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí phải lớn hơn 0.");

            var location = await _locationRepository.GetAsync(id);
            if (location == null)
                throw new Exception("Vị trí không tồn tại.");

            if (await _locationRepository.InUsedAsync(id))
                throw new Exception("Không thể xóa vị trí vì đang được sử dụng.");

            if (!await _locationRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí phải lớn hơn 0.");

            return await _locationRepository.InUsedAsync(id);
        }

        private async Task ValidateUniqueCodeAsync(Location location, bool isUpdate = false)
        {
            var items = await _locationRepository.ListAsync();
            if (items.Any(item => (!isUpdate || item.LocationId != location.LocationId) &&
                string.Equals(item.LocationCode?.Trim(), location.LocationCode, StringComparison.OrdinalIgnoreCase)))
                throw new System.ComponentModel.DataAnnotations.ValidationException("Mã vị trí đã tồn tại.");
        }

        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(Location? location)
        {
            var errors = new List<ValidationResult>();
            if (location == null)
            {
                errors.Add(new ValidationResult("Thông tin vị trí không được để trống.", new[] { string.Empty }));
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


            location.LocationName = location.LocationName?.Trim() ?? string.Empty;
            location.LocationCode = location.LocationCode?.Trim() ?? string.Empty;
            location.Floor = Clean(location.Floor);
            location.Room = Clean(location.Room);
            location.Shelf = Clean(location.Shelf);
            location.Description = Clean(location.Description);
            Required(location.LocationName, nameof(Location.LocationName), "Tên vị trí");
            Required(location.LocationCode, nameof(Location.LocationCode), "Mã vị trí");
            Text(location.LocationName, nameof(Location.LocationName), "Tên vị trí", NameMaxLength);
            Text(location.LocationCode, nameof(Location.LocationCode), "Mã vị trí", LocationCodeMaxLength);
            Text(location.Floor, nameof(Location.Floor), "Tầng", LocationPartMaxLength);
            Text(location.Room, nameof(Location.Room), "Phòng", LocationPartMaxLength);
            Text(location.Shelf, nameof(Location.Shelf), "Kệ", LocationPartMaxLength);
            Text(location.Description, nameof(Location.Description), "Mô tả", DescriptionMaxLength, multiline: true);
            if (location.LocationCode.Length > 0 && !Regex.IsMatch(location.LocationCode, @"\A[A-Za-z0-9_-]+\z"))
                Error(nameof(Location.LocationCode), "Mã vị trí chỉ được chứa chữ cái không dấu, chữ số, dấu gạch ngang và gạch dưới.");

            return errors;
        }

        private void ValidateLocation(Location location)
        {
            var errors = ValidateInput(location);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    }
}
