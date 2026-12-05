migrate((app) => {
  const existing = app.findRecordsByFilter("products", "slug = {:slug}", "", 1, 0, { slug: "komika" });
  if (existing.length) return;

  const product = new Record(app.findCollectionByNameOrId("products"));
  product.set("slug", "komika");
  product.set("name", "Komika");
  product.set("enabled", true);
  app.save(product);
});
