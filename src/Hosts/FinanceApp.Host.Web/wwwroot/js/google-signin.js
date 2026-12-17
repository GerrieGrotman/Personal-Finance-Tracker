window.financeGoogle = {
  render: function (clientId, dotnet) {
    if (!window.google || !google.accounts || !google.accounts.id) {
      return false;
    }

    google.accounts.id.initialize({
      client_id: clientId,
      callback: function (response) {
        dotnet.invokeMethodAsync("OnGoogleCredential", response.credential);
      }
    });
    var host = document.getElementById("google-button");
    if (host) {
      google.accounts.id.renderButton(host, { theme: "outline", size: "large" });
    }

    return true;
  }
};

window.financeSession = {
  save: function (json) {
    try { sessionStorage.setItem("finance.session", json); } catch (e) { }
  },
  load: function () {
    try { return sessionStorage.getItem("finance.session"); } catch (e) { return null; }
  },
  clear: function () {
    try { sessionStorage.removeItem("finance.session"); } catch (e) { }
    try {
      if (window.google && google.accounts && google.accounts.id) {
        google.accounts.id.disableAutoSelect();
      }
    } catch (e) { }
  }
};
