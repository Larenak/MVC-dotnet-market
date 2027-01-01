// Сквозной тест для локальной тестовой БД. Нужны Node.js, Playwright и Edge.
const { chromium } = require("playwright");
const { randomUUID } = require("node:crypto");
const assert = require("node:assert/strict");

const baseURL = process.env.MARKET_TEST_URL || "http://localhost:5217";
const id = randomUUID();
const password = randomUUID();
const product = "Тестовый товар " + id;

async function register(page, email, seller = false) {
    await page.goto("/Account/Register");
    await page.click(seller ? "#seller" : "#buyer");
    await page.fill("#Name", "Тест магазина");
    await page.fill("#Email", email);
    await page.fill("#Password", password);
    await page.fill("#Phone", "+79000000000");
    await page.click("main button");
    assert.equal(new URL(page.url()).pathname, seller ? "/Seller" : "/");
}

async function removeAccount(page) {
    await page.goto("/Account/Profile");
    await page.click("summary.danger");
    await page.fill("[name=password]", password);
    await page.click("button.danger");
    assert.equal(new URL(page.url()).pathname, "/");
    assert.equal(await page.locator("header a[href='/Account/Login']").count(), 1);
}

async function publish(page) {
    await page.goto("/Seller/Product");
    await page.fill("#Name", product);
    await page.selectOption("#Category", "Дом");
    await page.fill("#Description", "Проверка оформления и отмены");
    await page.fill("#Price", "123.45");
    await page.fill("#Weight", "50");
    await page.fill("#Country", "Россия");
    await page.fill("#Address", "Пермь, склад 1");
    await page.fill("#Quantity", "3");
    await page.click("main button");
    await page.click("a:text('Склады')");
    await page.locator("main input[name=address]").last().fill("Пермь, склад 2");
    await page.locator("main input[name=quantity]").last().fill("2");
    await page.click("main button:text('Добавить склад')");
    assert.equal(await page.locator(".row").count(), 2);
}

async function purchase(page) {
    await page.goto("/?q=" + id + "&min=100&max=130");
    assert.equal(await page.locator(".card").count(), 1);
    await page.click(".card form:not(.favorite) button");
    await page.goto("/Cart");
    await page.click("[aria-label='Увеличить']");
    await page.click(".summary a");
    await page.selectOption("[name=Pickup]", { index: 1 });
    await page.click(".summary button");
    assert.match(page.url(), /Orders\/Details/);
    assert.match(await page.locator(".total").innerText(), /246,9/);
    await page.fill(".row input[name=quantity]", "3");
    await page.click(".row button.quiet");
    assert.match(await page.locator(".total").innerText(), /370,35/);
    assert.equal(await page.evaluate(() => document.documentElement.scrollWidth), 320);
}

async function run() {
    assert(["localhost", "127.0.0.1"].includes(new URL(baseURL).hostname));
    const browser = await chromium.launch({ channel: "msedge" });
    try {
        const seller = await browser.newPage({ baseURL });
        const buyer = await browser.newPage({ baseURL, viewport: { width: 320, height: 800 } });
        const other = await browser.newPage({ baseURL });
        for (const page of [seller, buyer, other]) {
            page.setDefaultTimeout(6000);
            page.on("dialog", dialog => dialog.accept());
        }

        await Promise.all([
            register(seller, id + "@example.test", true),
            register(buyer, id + "@example.test"),
            register(other, "other" + id + "@example.test")
        ]);
        assert.equal((await seller.request.get("/Cart")).status(), 403);
        assert.equal((await buyer.request.get("/Seller")).status(), 403);
        assert.equal((await buyer.request.post("/Cart/Change/1")).status(), 400);
        await publish(seller);
        await purchase(buyer);
        assert.equal((await other.request.get(buyer.url())).status(), 404);

        await seller.goto("/Seller/Sales");
        await seller.fill("[name=quantity]", "1");
        await seller.click(".sale button");
        assert.equal(await seller.locator(".sale .row").count(), 2);
        await seller.locator(".sale button").last().click();
        assert.equal(await seller.locator(".sale .row").count(), 1);

        await buyer.click("aside .danger");
        await buyer.click("aside .danger");
        assert.equal(await buyer.locator("main .row").count(), 0);
        await seller.goto("/Seller");
        assert.match(await seller.locator("main .row").innerText(), /5 шт/);
        await seller.click("main .danger");
        assert.equal(await seller.locator("main .row").count(), 0);
        await Promise.all([removeAccount(buyer), removeAccount(seller), removeAccount(other)]);
        console.log("Проверки пройдены. Тестовые записи удалены.");
    } finally {
        await browser.close();
    }
}

run().catch(error => {
    console.error(error);
    process.exitCode = 1;
});
