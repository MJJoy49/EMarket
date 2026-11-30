// ---------- show / hide password icon ----------

var eyeOpen = '<i class="bi bi-eye icon" aria-hidden="true"></i>';
var eyeClosed = '<i class="bi bi-eye-slash icon" aria-hidden="true"></i>';

var passwordInputs = document.querySelectorAll("input[type=password]");
for (var p = 0; p < passwordInputs.length; p++) {
    addEyeButton(passwordInputs[p]);
}

function addEyeButton(input) {
    // Put the input inside a wrapper, then add the eye button
    var wrap = document.createElement("div");
    wrap.className = "password-wrap";
    input.parentElement.insertBefore(wrap, input);
    wrap.appendChild(input);

    var button = document.createElement("button");
    button.type = "button";
    button.className = "password-eye";
    button.setAttribute("aria-label", "Show or hide password");
    button.innerHTML = eyeOpen;
    wrap.appendChild(button);

    button.addEventListener("click", function () {
        if (input.type === "password") {
            input.type = "text";
            button.innerHTML = eyeClosed;
        } else {
            input.type = "password";
            button.innerHTML = eyeOpen;
        }
    });
}
