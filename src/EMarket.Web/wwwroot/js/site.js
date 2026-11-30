// Day / night button: change the theme with a small animation
var themeButton = document.getElementById("themeToggle");

if (themeButton) {
    themeButton.addEventListener("click", function () {
        var html = document.documentElement;
        var current = html.getAttribute("data-theme");

        var next = "light";
        if (current === "light") {
            next = "dark";
        }

        // Smooth color change while switching
        html.classList.add("theme-animating");
        html.setAttribute("data-theme", next);
        localStorage.setItem("theme", next);

        // Sun light (going to day) or moon glow (going to night)
        themeButton.classList.remove("pulse-sun", "pulse-moon");
        void themeButton.offsetWidth;
        if (next === "light") {
            themeButton.classList.add("pulse-moon");
        } else {
            themeButton.classList.add("pulse-sun");
        }

        // Clean up after the animation
        setTimeout(function () {
            html.classList.remove("theme-animating");
            themeButton.classList.remove("pulse-sun", "pulse-moon");
        }, 900);
    });
}

// When a popup closes, go back to the main page link (no page reload)
document.addEventListener("hidden.bs.modal", function () {
  if (window.location.pathname !== "/") {
    window.history.replaceState({}, "", "/");
  }
});
