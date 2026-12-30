// The extension downloads the file itself, because Firefox can block repeated downloads started by a page
chrome.action.onClicked.addListener(async (tab) => {
    const [{ result: html }] = await chrome.scripting.executeScript({
        target: { tabId: tab.id },
        injectImmediately: true, // don't wait for a page that never finishes loading
        func: () => "<!DOCTYPE html>\n" + document.documentElement.outerHTML
    });

    const url = URL.createObjectURL(new Blob([html], { type: "text/html" }));
    setTimeout(() => URL.revokeObjectURL(url), 10000);
    await chrome.downloads.download({
        url,
        filename: `${new URL(tab.url).hostname}-${Date.now()}.html`,
        saveAs: false
    });
});
