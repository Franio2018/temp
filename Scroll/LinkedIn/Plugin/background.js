chrome.action.onClicked.addListener(async (tab) => {
    await chrome.scripting.executeScript({
        target: { tabId: tab.id },
        func: savePageHtml
    });
});

// Runs inside the page
function savePageHtml() {
    const html = "<!DOCTYPE html>\n" + document.documentElement.outerHTML;
    const blob = new Blob([html], { type: "text/html" });
    const url = URL.createObjectURL(blob);

    const a = document.createElement("a");
    a.href = url;
    a.download = `${location.hostname}-${Date.now()}.html`;
    a.click();

    setTimeout(() => URL.revokeObjectURL(url), 10000);
}