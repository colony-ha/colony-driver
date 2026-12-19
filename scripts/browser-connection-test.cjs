const { chromium } = require("playwright");

(async () => {
  const browser = await chromium.launch({ headless: true });
  try {
    const page = await browser.newPage();
    page.on("console", msg => console.log("BROWSER:", msg.type(), msg.text()));
    page.on("pageerror", error => console.error("PAGEERROR:", error.message));

    await page.goto("https://colony-driver.pages.dev/", {
      waitUntil: "domcontentloaded",
      timeout: 60000
    });

    const result = await page.evaluate(async () => {
      const health = await fetch("http://127.0.0.1:47831/health", { mode: "cors" });
      if (!health.ok) throw new Error("Health fetch returned HTTP " + health.status);

      const response = await fetch("http://127.0.0.1:47831/scan", {
        method: "POST",
        mode: "cors",
        headers: { "Content-Type": "application/json" },
        body: "{}"
      });
      if (!response.ok) throw new Error("Scan fetch returned HTTP " + response.status);

      const data = await response.json();
      if (!data.computer || !Array.isArray(data.devices) || data.devices.length === 0) {
        throw new Error("Browser received incomplete scan data");
      }
      return { deviceCount: data.devices.length, computer: data.computer };
    });

    console.log("REAL CHROMIUM PASS:", JSON.stringify(result));
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error("REAL CHROMIUM FAIL:", error);
  process.exit(1);
});
