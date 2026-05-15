// SnipURL — Global JS utilities

// Copy to clipboard with visual feedback
function copyToClipboard(text, iconEl) {
    navigator.clipboard.writeText(text).then(() => {
        if (iconEl) {
            const orig = iconEl.className;
            iconEl.className = 'bi bi-check2 text-success';
            setTimeout(() => iconEl.className = orig, 2000);
        }
    });
}

// Format numbers with commas
function formatNumber(n) {
    return n?.toLocaleString('en-IN') ?? '0';
}
