// Auth pages: live password feedback, show/hide toggles, and client-side guards.
(function () {
  'use strict';

  var messages = document.documentElement.lang === 'ar' ? {
    required: 'هذا الحقل مطلوب.',
    email: 'أدخل بريداً إلكترونياً صحيحاً.',
    phone: 'أدخل رقم محمول مصري صحيح (مثال: 01012345678).',
    password: 'استخدم ٨ أحرف على الأقل، بما في ذلك حرفاً ورمزاً خاصاً.',
    match: 'كلمتا المرور غير متطابقتين.',
    matchOk: 'كلمتا المرور متطابقتان.',
    tooShort: 'هذا الحقل قصير جداً.',
    invalid: 'القيمة غير صحيحة.',
    show: 'إظهار',
    hide: 'إخفاء'
  } : {
    required: 'This field is required.',
    email: 'Enter a valid email address.',
    phone: 'Enter a valid Egyptian mobile number (e.g. 01012345678).',
    password: 'Use at least 8 characters, including a letter and a special character.',
    match: 'Passwords do not match.',
    matchOk: 'Passwords match.',
    tooShort: 'This value is too short.',
    invalid: 'This value is not valid.',
    show: 'Show',
    hide: 'Hide'
  };

  function fieldOf(input) {
    return input.closest('.sq-field') || input.parentElement;
  }

  function errorSpan(input) {
    var field = fieldOf(input);
    var byFor = field && input.id ? field.querySelector('[data-valmsg-for="' + CSS.escape(input.id) + '"]') : null;
    return byFor || (field ? field.querySelector('.sq-error') : null);
  }

  function setError(input, message) {
    var span = errorSpan(input);
    if (span) span.textContent = message;
    var invalid = Boolean(message);
    input.setAttribute('aria-invalid', invalid ? 'true' : 'false');
    input.classList.toggle('is-invalid', invalid);
    var field = fieldOf(input);
    if (field && field.classList) field.classList.toggle('has-error', invalid);
  }

  function rules(value) {
    return {
      length: value.length >= 8,
      letter: /[A-Za-z]/.test(value),
      special: /[^A-Za-z0-9]/.test(value)
    };
  }

  function isSkippable(input) {
    return ['hidden', 'submit', 'button', 'checkbox', 'radio'].indexOf(input.type) !== -1;
  }

  function summaryEl(form) {
    return form.querySelector('[data-auth-summary]') || form.querySelector('[asp-validation-summary]') || form.querySelector('.sq-summary');
  }

  document.querySelectorAll('[data-password-rule]').forEach(function (input) {
    var hint = fieldOf(input).querySelector('[data-password-hint]');
    if (!hint) return;
    var rows = Array.prototype.slice.call(hint.querySelectorAll('[data-rule]'));
    var update = function () {
      var value = input.value || '';
      var result = rules(value);
      rows.forEach(function (row) {
        var ok = result[row.getAttribute('data-rule')];
        row.classList.toggle('sq-rule-ok', ok);
        row.classList.toggle('sq-rule-bad', value.length > 0 && !ok);
      });
      setError(input, value.length > 0 && !(result.length && result.letter && result.special)
        ? messages.password
        : '');
    };
    input.addEventListener('input', update);
    input.addEventListener('blur', update);
    update();
  });

  document.querySelectorAll('[data-match-password]').forEach(function (confirm) {
    var source = document.getElementById(confirm.getAttribute('data-match-password'));
    var message = fieldOf(confirm).querySelector('[data-password-match-message]');
    var update = function () {
      if (!source) return;
      var value = confirm.value || '';
      var matches = value.length > 0 && value === source.value;
      if (message) {
        message.textContent = value ? (matches ? messages.matchOk : messages.match) : '';
        message.classList.toggle('sq-match-ok', matches);
        message.classList.toggle('sq-match-bad', Boolean(value) && !matches);
      }
      setError(confirm, value && !matches ? messages.match : '');
    };
    source.addEventListener('input', update);
    confirm.addEventListener('input', update);
    confirm.addEventListener('blur', update);
    update();
  });

  document.querySelectorAll('[data-password-toggle]').forEach(function (button) {
    var input = document.getElementById(button.getAttribute('data-password-toggle'));
    if (!input) return;
    button.addEventListener('click', function () {
      var show = input.type === 'password';
      input.type = show ? 'text' : 'password';
      button.textContent = show ? messages.hide : messages.show;
      button.setAttribute('aria-pressed', show ? 'true' : 'false');
      button.setAttribute('aria-label', show ? messages.hide : messages.show);
      input.focus();
    });
  });

  function validate(input) {
    var raw = input.value || '';
    var value = input.type === 'password' ? raw : raw.trim();

    if (input.hasAttribute('data-password-rule')) {
      if (!value) {
        setError(input, input.required ? messages.required : '');
        return { valid: !input.required, message: input.required ? messages.required : '' };
      }
      var result = rules(value);
      var valid = result.length && result.letter && result.special;
      setError(input, valid ? '' : messages.password);
      return { valid: valid, message: valid ? '' : messages.password };
    }

    if (input.hasAttribute('data-match-password')) {
      var source = document.getElementById(input.getAttribute('data-match-password'));
      var sourceValue = source ? (source.value || '') : '';
      var matches = source && value.length > 0 && value === sourceValue;
      if (!value) {
        setError(input, input.required ? messages.required : '');
        return { valid: !input.required, message: input.required ? messages.required : '' };
      }
      setError(input, matches ? '' : messages.match);
      return { valid: matches, message: matches ? '' : messages.match };
    }

    if (input.required && !value) {
      setError(input, messages.required);
      return { valid: false, message: messages.required };
    }
    if (!value) {
      setError(input, '');
      return { valid: true, message: '' };
    }
    if (input.type === 'email' && input.validity.typeMismatch) {
      setError(input, messages.email);
      return { valid: false, message: messages.email };
    }
    if (input.minLength > 0 && value.length < input.minLength) {
      var shortMessage = input.type === 'password' ? messages.password : messages.tooShort;
      setError(input, shortMessage);
      return { valid: false, message: shortMessage };
    }
    if (input.getAttribute('pattern') && !new RegExp('^(?:' + input.getAttribute('pattern') + ')$').test(value)) {
      var patternMessage = input.name === 'Phone' ? messages.phone : messages.invalid;
      setError(input, patternMessage);
      return { valid: false, message: patternMessage };
    }
    setError(input, '');
    return { valid: true, message: '' };
  }

  document.querySelectorAll('form.sq-auth-form').forEach(function (form) {
    var summary = summaryEl(form);

    // Focus the first server-side invalid field so errors are noticeable.
    var firstServerInvalid = form.querySelector('.input-validation-error, [aria-invalid="true"]');
    if (firstServerInvalid && typeof firstServerInvalid.focus === 'function') {
      firstServerInvalid.focus({ preventScroll: true });
      try { firstServerInvalid.scrollIntoView({ block: 'center', behavior: 'smooth' }); } catch (e) { /* ignore */ }
    }

    form.addEventListener('submit', function (event) {
      var firstInvalid = null;
      var issues = [];
      form.querySelectorAll('input, textarea, select').forEach(function (input) {
        if (isSkippable(input)) return;
        var result = validate(input);
        if (!result.valid) {
          if (result.message && issues.indexOf(result.message) === -1) issues.push(result.message);
          if (!firstInvalid) firstInvalid = { input: input, message: result.message };
        }
      });
      if (firstInvalid) {
        event.preventDefault();
        if (summary) {
          summary.innerHTML = '';
          if (issues.length <= 1) {
            summary.textContent = firstInvalid.message;
          } else {
            var ul = document.createElement('ul');
            issues.forEach(function (m) {
              var li = document.createElement('li');
              li.textContent = m;
              ul.appendChild(li);
            });
            summary.appendChild(ul);
          }
        }
        firstInvalid.input.focus();
        try { firstInvalid.input.scrollIntoView({ block: 'center', behavior: 'smooth' }); } catch (e) { /* ignore */ }
        return;
      }
      if (summary) { summary.textContent = ''; summary.innerHTML = ''; }
    });

    form.querySelectorAll('input, textarea, select').forEach(function (input) {
      if (isSkippable(input)) return;
      var clear = function () {
        if (!input.hasAttribute('data-password-rule') && !input.hasAttribute('data-match-password')) {
          // Keep live validation for pattern/required while typing: revalidate softly.
          if (input.value) validate(input); else setError(input, '');
        }
        if (summary && !form.querySelector('.is-invalid, .input-validation-error')) {
          summary.textContent = '';
          summary.innerHTML = '';
        }
      };
      input.addEventListener('input', clear);
      input.addEventListener('blur', function () {
        if (input.value || input.hasAttribute('data-match-password')) validate(input);
      });
    });
  });
})();