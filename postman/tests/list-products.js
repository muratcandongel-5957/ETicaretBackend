pm.test('Products respond with HTTP 200', () => {
    pm.response.to.have.status(200);
});

pm.test('Response is a product list', () => {
    const products = pm.response.json();
    pm.expect(products).to.be.an('array');

    for (const product of products) {
        pm.expect(product).to.have.all.keys('id', 'name', 'stock', 'price', 'createdDate', 'updatedDate');
        pm.expect(product.id).to.be.a('string');
        pm.expect(product.name).to.be.a('string');
        pm.expect(product.stock).to.be.a('number');
        pm.expect(product.price).to.be.a('number');
    }
});
