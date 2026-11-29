import { test } from 'node:test';
import assert from 'node:assert/strict';
import { formatPassageTime, formatRuleDate, parsePassageTime } from './passageDate.js';

test('formats and parses Swedish local passage times without timezone conversion', () => {
  assert.equal(formatPassageTime('2026-11-29T16:33:00'), '2026-11-29 16:33');
  assert.equal(parsePassageTime('2026-11-29 16:33'), '2026-11-29T16:33');
  assert.equal(parsePassageTime('2000-02-29 00:00'), '2000-02-29T00:00');
  assert.equal(parsePassageTime('2099-12-31 23:59'), '2099-12-31T23:59');
  assert.equal(parsePassageTime('1900-01-01 00:00'), '1900-01-01T00:00');
});

test('rejects invalid formats and calendar dates', () => {
  for (const value of ['29/11/2026 16:33', '2026-11-29 1633', '2026-02-29 12:00', '2026-13-31 12:00',
    '2026-11-00 12:00', '2026-11-31 12:00', '2026-11-29 24:00', '2026-11-29 23:60',
    '1900-02-29 12:00', '1899-12-31 12:00', '']) {
    assert.throws(() => parsePassageTime(value), Error, value);
  }
});

test('formats rule timestamps in Swedish time without seconds', () => {
  assert.equal(formatRuleDate('2026-11-29T15:33:49.763Z'), '2026-11-29 16:33');
  assert.equal(formatRuleDate('2026-06-29T15:33:49Z'), '2026-06-29 17:33');
});
