// Việt hóa thông báo kiểm tra dữ liệu có sẵn của trình duyệt.
(() => {
    const messages = new WeakMap();

    function clearMessage(field) {
        if (messages.has(field)) {
            // Giữ nguyên thông báo nghiệp vụ do script khác thiết lập.
            if (field.validationMessage === messages.get(field)) field.setCustomValidity('');
            messages.delete(field);
        }
    }

    document.addEventListener('invalid', event => {
        const field = event.target;
        if (typeof field.setCustomValidity !== 'function') return;
        clearMessage(field);
        const validity = field.validity;
        if (validity.customError) return;

        let message = 'Dữ liệu nhập không hợp lệ. Vui lòng kiểm tra lại.';
        if (validity.valueMissing) {
            message = field.tagName === 'SELECT' ? 'Vui lòng chọn một giá trị.' :
                (field.type === 'checkbox' ? 'Vui lòng đánh dấu ô này.' : 'Vui lòng nhập thông tin này.');
        } else if (validity.typeMismatch) {
            message = field.type === 'email' ? 'Vui lòng nhập email đúng định dạng, ví dụ: ten@example.com.' :
                (field.type === 'url' ? 'Vui lòng nhập địa chỉ website hợp lệ, ví dụ: https://example.com.' : 'Dữ liệu không đúng định dạng.');
        } else if (validity.badInput) {
            message = field.type === 'number' ? 'Vui lòng nhập một số hợp lệ.' : 'Vui lòng nhập giá trị hợp lệ.';
        } else if (validity.rangeUnderflow) {
            message = `Giá trị phải lớn hơn hoặc bằng ${field.min}.`;
        } else if (validity.rangeOverflow) {
            message = `Giá trị phải nhỏ hơn hoặc bằng ${field.max}.`;
        } else if (validity.tooLong) {
            message = `Vui lòng nhập tối đa ${field.maxLength} ký tự.`;
        } else if (validity.tooShort) {
            message = `Vui lòng nhập ít nhất ${field.minLength} ký tự.`;
        } else if (validity.patternMismatch) {
            message = field.title ? `Dữ liệu không đúng định dạng. ${field.title}.` : 'Dữ liệu không đúng định dạng yêu cầu.';
        } else if (validity.stepMismatch) {
            message = field.step === '1' || (!field.step && field.type === 'number') ?
                'Vui lòng nhập số nguyên.' : `Vui lòng nhập giá trị theo bước ${field.step}.`;
        }
        field.setCustomValidity(message);
        messages.set(field, message);
    }, true);

    document.addEventListener('input', event => clearMessage(event.target), true);
    document.addEventListener('change', event => clearMessage(event.target), true);
    document.addEventListener('reset', event => {
        for (const field of event.target.elements) clearMessage(field);
    }, true);
})();
