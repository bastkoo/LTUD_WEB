using System.ComponentModel.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.DataLayer.Interfaces;

namespace SLib23T1080004.BussinesLayer
{
    public class MemberTypeService
    {
        public const int ShortNameMaxLength = 100;

        private readonly IMemberTypeRepository _memberTypeRepository;

        public MemberTypeService(IMemberTypeRepository memberTypeRepository)
        {
            _memberTypeRepository = memberTypeRepository
                ?? throw new Exception("MemberTypeRepository không được null.");
        }

        // Lấy danh sách loại thành viên
        public async Task<IEnumerable<MemberType>> ListAsync()
        {
            var memberTypes = await _memberTypeRepository.ListAsync();

            if (memberTypes == null)
                throw new Exception("Không thể lấy danh sách loại thành viên.");

            return memberTypes;
        }

        // Lấy loại thành viên theo mã
        public async Task<MemberType?> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại thành viên phải lớn hơn 0.");

            return await _memberTypeRepository.GetAsync(id);
        }

        // Thêm loại thành viên
        public async Task<int> AddAsync(MemberType memberType)
        {
            ValidateMemberType(memberType);

            var id = await _memberTypeRepository.AddAsync(memberType);
            if (id <= 0)
                throw new InvalidOperationException("Không thể thêm dữ liệu.");
            return id;
        }

        // Cập nhật loại thành viên
        public async Task<bool> UpdateAsync(MemberType memberType)
        {
            ValidateMemberType(memberType);

            if (memberType.MemberTypeId <= 0)
                throw new Exception("Mã loại thành viên phải lớn hơn 0.");

            var existingMemberType =
                await _memberTypeRepository.GetAsync(memberType.MemberTypeId);

            if (existingMemberType == null)
                throw new Exception("Loại thành viên không tồn tại.");


            if (!await _memberTypeRepository.UpdateAsync(memberType))
                throw new InvalidOperationException("Không thể cập nhật dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        // Xóa loại thành viên
        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại thành viên phải lớn hơn 0.");

            var memberType = await _memberTypeRepository.GetAsync(id);

            if (memberType == null)
                throw new Exception("Loại thành viên không tồn tại.");

            bool inUsed = await _memberTypeRepository.InUsedAsync(id);

            if (inUsed)
                throw new Exception(
                    "Không thể xóa loại thành viên vì đang được sử dụng.");

            if (!await _memberTypeRepository.DeleteAsync(id))
                throw new InvalidOperationException("Không thể xóa dữ liệu. Bản ghi có thể đã bị xóa.");

            return true;
        }

        // Kiểm tra loại thành viên có đang được sử dụng hay không
        public async Task<bool> InUseAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã loại thành viên phải lớn hơn 0.");

            return await _memberTypeRepository.InUsedAsync(id);
        }

        // Kiểm tra dữ liệu đầu vào
        /// <summary>Chuẩn hóa và kiểm tra các trường nhập liệu trước khi thêm hoặc sửa.</summary>
        public IReadOnlyList<ValidationResult> ValidateInput(MemberType? memberType)
        {
            var errors = new List<ValidationResult>();
            if (memberType == null)
            {
                errors.Add(new ValidationResult("Thông tin loại thành viên không được để trống.", new[] { string.Empty }));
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


            memberType.TypeName = memberType.TypeName?.Trim() ?? string.Empty;
            Required(memberType.TypeName, nameof(MemberType.TypeName), "Tên loại thành viên");
            Text(memberType.TypeName, nameof(MemberType.TypeName), "Tên loại thành viên", ShortNameMaxLength);
            if (memberType.MaxActiveLoans < 1 || memberType.MaxActiveLoans > 50)
                Error(nameof(MemberType.MaxActiveLoans), "Số sách mượn tối đa phải từ 1 đến 50.");
            if (memberType.LoanPeriodDays < 1 || memberType.LoanPeriodDays > 365)
                Error(nameof(MemberType.LoanPeriodDays), "Thời hạn mượn phải từ 1 đến 365 ngày.");
            if (memberType.MaxRenewals < 0 || memberType.MaxRenewals > 10)
                Error(nameof(MemberType.MaxRenewals), "Số lần gia hạn phải từ 0 đến 10.");

            return errors;
        }

        private void ValidateMemberType(MemberType memberType)
        {
            var errors = ValidateInput(memberType);
            if (errors.Count > 0)
                throw new ValidationException(string.Join(Environment.NewLine, errors.Select(e => e.ErrorMessage)));
        }

    }
}
