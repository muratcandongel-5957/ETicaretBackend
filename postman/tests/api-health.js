pm.test('API responds with HTTP 200', () => {
    pm.response.to.have.status(200);
});

pm.test('API status is ok', () => {
    pm.expect(pm.response.json().status).to.eql('ok');
});
