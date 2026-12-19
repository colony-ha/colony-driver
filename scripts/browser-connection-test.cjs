const { chromium } = require("playwright");

(async () => {
  const origin = "https://colony-driver.pages.dev";
  const browser = await chromium.launch({ headless: true });
  try {
    const context = await browser.newContext();
    const page = await context.newPage();
    page.on("console", msg => console.log("BROWSER:", msg.type(), msg.text()));
    page.on("pageerror", error => console.error("PAGEERROR:", error.message));
    await page.goto(origin + "/", { waitUntil: "domcontentloaded", timeout: 60000 });

    let initialPermission = "unsupported";
    try {
      initialPermission = await page.evaluate(async () =>
        (await navigator.permissions.query({ name: "loopback-network" })).state
      );
    } catch {}
    console.log("LOOPBACK PERMISSION BEFORE GRANT:", initialPermission);

    // Simulate the user's explicit approval for this origin only.
    // This keeps Chromium LNA enabled; it does not bypass browser security.
    await context.grantPermissions(["local-network-access"], { origin });
    const granted = await page.evaluate(async () =>
      (await navigator.permissions.query({ name: "loopback-network" })).state
    );
    if (granted !== "granted") throw new Error("Chromium did not grant loopback-network.");

    const diagnostic = await page.evaluate(async () => {
      const response = await fetch("http://127.0.0.1:47831/specifications", {
        mode: "cors", cache: "no-store", targetAddressSpace: "loopback"
      });
      return { status: response.status, body: await response.text() };
    });
    console.log("SPECIFICATIONS ENDPOINT DIAGNOSTIC:", JSON.stringify(diagnostic));
    if (diagnostic.status !== 200)
      throw new Error("Specifications endpoint failed: HTTP " + diagnostic.status + " " + diagnostic.body);
    const diagnosticData = JSON.parse(diagnostic.body);
    const networkSpeeds = (diagnosticData.network || []).map(adapter => adapter.speed || "");
    if (networkSpeeds.some(speed => /9223372036|1844674407/i.test(speed)))
      throw new Error("Invalid WMI network speed leaked into specifications: " + JSON.stringify(networkSpeeds));

    await page.locator("#scanBtn").click();
    await page.waitForFunction(() =>
      (document.querySelector("#scanSummary")?.textContent || "").includes("Scan completed.") ||
      (document.querySelector("#scanSummary")?.textContent || "").includes("Could not connect") ||
      (document.querySelector("#scanSummary")?.textContent || "").includes("blocked"),
      { timeout: 60000 }
    );
    const result = await page.evaluate(() => ({
      summary: document.querySelector("#scanSummary")?.textContent || "",
      computer: document.querySelector("#computerInfo")?.textContent || "",
      deviceCount: document.querySelectorAll("#deviceResults .scan-row").length
    }));
    if (!result.summary.includes("Scan completed.") || result.deviceCount < 1)
      throw new Error("Chromium scan returned incomplete data: " + JSON.stringify(result));
    console.log("REAL CHROMIUM LNA PASS:", JSON.stringify({ initialPermission, granted, ...result }));

    await page.locator("#specsBtn").click();
    await page.waitForFunction(() =>
      (document.querySelector("#specsSummary")?.textContent || "").includes("PC specifications loaded.") ||
      (document.querySelector("#specsSummary")?.textContent || "").includes("Could not read")
    , { timeout: 60000 });
    const specs = await page.evaluate(() => ({
      summary: document.querySelector("#specsSummary")?.textContent || "",
      cards: document.querySelectorAll("#specGrid .spec-card").length,
      text: document.querySelector("#specGrid")?.textContent || ""
    }));
    if (!specs.summary.includes("PC specifications loaded.") || specs.cards < 3 ||
        !specs.text.includes("PROCESSOR") || !specs.text.includes("MEMORY / RAM"))
      throw new Error("PC specifications endpoint returned incomplete data: " + JSON.stringify(specs));
    console.log("REAL CHROMIUM SPECIFICATIONS PASS:", JSON.stringify({ summary: specs.summary, cards: specs.cards }));
    await context.close();
  } finally {
    await browser.close();
  }
})().catch(error => {
  console.error("REAL CHROMIUM LNA FAIL:", error);
  process.exit(1);
});
