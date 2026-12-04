(function () {
  'use strict';

  function elements() {
    return {
      gate: document.getElementById('license-gate'),
      form: document.getElementById('license-card'),
      username: document.getElementById('license-username'),
      password: document.getElementById('license-password'),
      submit: document.getElementById('license-submit'),
      error: document.getElementById('license-error'),
      session: document.getElementById('license-session'),
      user: document.getElementById('license-user'),
      logout: document.getElementById('license-logout')
    };
  }

  function sessionKey(config) {
    return config.sessionKey || ('unity-license:' + config.productSlug);
  }

  async function request(apiBase, path, options) {
    let response;
    try {
      response = await fetch(apiBase.replace(/\/$/, '') + path, options);
    } catch (cause) {
      const error = new Error('ارتباط با سرور برقرار نشد.');
      error.status = 0;
      error.cause = cause;
      throw error;
    }

    let data = {};
    try { data = await response.json(); } catch (_) {}
    if (!response.ok) {
      const error = new Error(data.message || 'خطا در ارتباط با سرور');
      error.status = response.status;
      throw error;
    }
    return data;
  }

  function authHeaders(token) {
    return { Authorization: token, 'Content-Type': 'application/json' };
  }

  function filterValue(value) {
    return String(value || '').replace(/["\\]/g, '');
  }

  function login(apiBase, username, password) {
    return request(apiBase, '/api/collections/users/auth-with-password', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ identity: username, password: password })
    });
  }

  function refresh(apiBase, token) {
    return request(apiBase, '/api/collections/users/auth-refresh', {
      method: 'POST',
      headers: authHeaders(token)
    });
  }

  async function findProduct(apiBase, token, slug) {
    const query = new URLSearchParams({
      page: '1',
      perPage: '1',
      filter: `slug = "${filterValue(slug)}" && enabled = true`
    });
    const result = await request(apiBase, '/api/collections/products/records?' + query, {
      headers: authHeaders(token)
    });
    return result.items && result.items[0];
  }

  async function findEntitlement(apiBase, token, userId, productId) {
    const query = new URLSearchParams({
      page: '1',
      perPage: '1',
      filter: `user = "${filterValue(userId)}" && product = "${filterValue(productId)}" && status = "active"`
    });
    const result = await request(apiBase, '/api/collections/entitlements/records?' + query, {
      headers: authHeaders(token)
    });
    return result.items && result.items[0];
  }

  function isExpired(entitlement) {
    if (!entitlement.expiresAt) return false;
    const expires = Date.parse(entitlement.expiresAt);
    return Number.isFinite(expires) && expires <= Date.now();
  }

  async function verify(config, auth) {
    const product = await findProduct(config.apiBase, auth.token, config.productSlug);
    if (!product) throw new Error('این محصول فعال نیست یا در سیستم ثبت نشده است.');
    const entitlement = await findEntitlement(config.apiBase, auth.token, auth.record.id, product.id);
    if (!entitlement) throw new Error('برای این حساب مجوز فعال این بازی پیدا نشد.');
    if (isExpired(entitlement)) throw new Error('اعتبار این مجوز به پایان رسیده است.');
    return { auth: auth, product: product, entitlement: entitlement };
  }

  function save(config, auth) {
    sessionStorage.setItem(sessionKey(config), JSON.stringify({ token: auth.token }));
  }

  function clear(config) {
    sessionStorage.removeItem(sessionKey(config));
  }

  function reveal(ui, result) {
    ui.gate.style.display = 'none';
    ui.session.style.display = 'flex';
    ui.user.textContent = result.auth.record.username || result.auth.record.email || 'کاربر';
  }

  function friendlyMessage(error) {
    if (error && (error.status === 400 || error.status === 401)) return 'نام کاربری یا رمز عبور صحیح نیست.';
    if (error && error.status === 0) return 'ارتباط با سرور برقرار نشد.';
    return (error && error.message) || 'ورود انجام نشد. دوباره تلاش کنید.';
  }

  async function authorize(config) {
    if (!config || !config.apiBase || !config.productSlug) {
      throw new Error('apiBase و productSlug باید تنظیم شوند.');
    }

    const ui = elements();
    ui.logout.addEventListener('click', function () {
      clear(config);
      location.reload();
    });

    let cached = null;
    try { cached = JSON.parse(sessionStorage.getItem(sessionKey(config)) || 'null'); }
    catch (_) { clear(config); }

    if (cached && cached.token) {
      try {
        const auth = await refresh(config.apiBase, cached.token);
        const result = await verify(config, auth);
        save(config, auth);
        reveal(ui, result);
        return result;
      } catch (_) {
        clear(config);
      }
    }

    return new Promise(function (resolve) {
      ui.form.addEventListener('submit', async function (event) {
        event.preventDefault();
        ui.submit.disabled = true;
        ui.submit.textContent = 'در حال بررسی…';
        ui.error.textContent = '';
        try {
          const auth = await login(config.apiBase, ui.username.value.trim(), ui.password.value);
          const result = await verify(config, auth);
          save(config, auth);
          ui.password.value = '';
          reveal(ui, result);
          resolve(result);
        } catch (error) {
          clear(config);
          ui.error.textContent = friendlyMessage(error);
        } finally {
          ui.submit.disabled = false;
          ui.submit.textContent = 'ورود و اجرای بازی';
        }
      });
    });
  }

  window.LicenseGate = { authorize: authorize, clear: clear };
})();
