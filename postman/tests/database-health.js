pm.test('Database responds with HTTP 200', () => {
    pm.response.to.have.status(200);
});

pm.test('PostgreSQL is available', () => {
    const body = pm.response.json();
    pm.expect(body.status).to.eql('ok');
    pm.expect(body.database).to.eql('postgresql');
});
