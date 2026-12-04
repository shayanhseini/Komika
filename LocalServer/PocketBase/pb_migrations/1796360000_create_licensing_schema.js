/// <reference path="../pb_data/types.d.ts" />

migrate((app) => {
  const users = app.findCollectionByNameOrId("users")

  // Buyers can authenticate, but only a PocketBase administrator can manage them.
  users.createRule = null
  users.updateRule = null
  users.deleteRule = null
  users.listRule = "id = @request.auth.id"
  users.viewRule = "id = @request.auth.id"
  users.authRule = "disabled = false"

  const email = users.fields.getByName("email")
  email.required = false

  users.fields.add(new TextField({
    name: "username",
    required: true,
    min: 3,
    max: 50,
    pattern: "^[a-zA-Z0-9._-]+$",
    presentable: true,
  }))
  users.fields.add(new TextField({ name: "company", max: 120 }))
  users.fields.add(new BoolField({ name: "disabled" }))
  users.passwordAuth.enabled = true
  users.passwordAuth.identityFields = ["username"]
  users.addIndex("idx_users_username", true, "username", "")
  app.save(users)

  const products = new Collection({
    type: "base",
    name: "products",
    listRule: "@request.auth.id != '' && enabled = true",
    viewRule: "@request.auth.id != '' && enabled = true",
    createRule: null,
    updateRule: null,
    deleteRule: null,
    fields: [
      { type: "text", name: "slug", required: true, min: 2, max: 80, pattern: "^[a-z0-9-]+$" },
      { type: "text", name: "name", required: true, max: 150, presentable: true },
      { type: "text", name: "description", max: 2000 },
      { type: "bool", name: "enabled" },
    ],
    indexes: ["CREATE UNIQUE INDEX idx_products_slug ON products (slug)"],
  })
  app.save(products)

  const entitlements = new Collection({
    type: "base",
    name: "entitlements",
    listRule: "user = @request.auth.id && status = 'active'",
    viewRule: "user = @request.auth.id && status = 'active'",
    createRule: null,
    updateRule: null,
    deleteRule: null,
    fields: [
      { type: "relation", name: "user", required: true, maxSelect: 1, collectionId: users.id, cascadeDelete: true },
      { type: "relation", name: "product", required: true, maxSelect: 1, collectionId: products.id, cascadeDelete: true },
      { type: "text", name: "status", required: true, max: 20, pattern: "^(active|suspended|expired)$" },
      { type: "date", name: "expiresAt" },
      { type: "number", name: "maxUsers", min: 1, max: 2 },
      { type: "text", name: "note", max: 1000 },
    ],
    indexes: ["CREATE UNIQUE INDEX idx_entitlements_user_product ON entitlements (user, product)"],
  })
  app.save(entitlements)
}, (app) => {
  try { app.delete(app.findCollectionByNameOrId("entitlements")) } catch (_) {}
  try { app.delete(app.findCollectionByNameOrId("products")) } catch (_) {}

  const users = app.findCollectionByNameOrId("users")
  users.fields.removeByName("username")
  users.fields.removeByName("company")
  users.fields.removeByName("disabled")
  users.removeIndex("idx_users_username")
  users.passwordAuth.identityFields = ["email"]
  users.createRule = ""
  users.updateRule = "id = @request.auth.id"
  users.deleteRule = "id = @request.auth.id"
  users.authRule = ""
  users.fields.getByName("email").required = true
  app.save(users)
})
