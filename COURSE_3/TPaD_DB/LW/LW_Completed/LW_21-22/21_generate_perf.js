// Запуск: node 21_generate_perf.js
// Один и тот же 21_data.sql загрузить по одному разу в пустую booking_perf каждой СУБД.
const fs = require('node:fs');
const filename = require('node:path').join(__dirname, '21_data.sql');
const start = Date.UTC(2026, 0, 1);
const status = ['created', 'confirmed', 'cancelled'];
let sql = '';
for (let batch = 0; batch < 100; batch++) {
  const values = [];
  for (let i = 0; i < 1000; i++) {
    const n = batch * 1000 + i;
    const time = new Date(start + n * 60000).toISOString().slice(0, 19).replace('T', ' ');
    values.push(`(${1 + n % 1000},'${time}','${status[n % 3]}')`);
  }
  sql += 'INSERT INTO booking_perf (employee_id, starts_at, status) VALUES\n'
       + values.join(',\n') + ';\n';
}
fs.writeFileSync(filename, sql, 'utf8');
