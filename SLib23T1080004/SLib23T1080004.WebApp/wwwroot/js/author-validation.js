(() => {
    const birth = document.querySelector('input[name="BirthDate"]');
    const death = document.querySelector('input[name="DeathDate"]');
    if (!birth || !death) return;

    function validateDates() {
        birth.setCustomValidity('');
        death.setCustomValidity('');
        if (birth.value && birth.value > birth.max) {
            birth.setCustomValidity('Ngày sinh không được ở tương lai.');
        }
        if (death.value && death.value > death.max) {
            death.setCustomValidity('Ngày mất không được ở tương lai.');
        } else if (birth.value && death.value && death.value <= birth.value) {
            death.setCustomValidity('Ngày mất phải sau ngày sinh.');
        }
    }

    birth.addEventListener('input', validateDates);
    death.addEventListener('input', validateDates);
    validateDates();
})();
