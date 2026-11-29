package se.toolcalculator.domain;

import org.junit.jupiter.api.Test;

import java.time.LocalTime;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

class TollFeePeriodRuleTest {
    @Test
    void includesStartButExcludesEnd() {
        TollFeePeriodRule period = new TollFeePeriodRule(LocalTime.of(6, 0), LocalTime.of(7, 0), 8);
        assertFalse(period.includes(LocalTime.of(5, 59)));
        assertTrue(period.includes(LocalTime.of(6, 0)));
        assertTrue(period.includes(LocalTime.of(6, 59)));
        assertFalse(period.includes(LocalTime.of(7, 0)));
    }

    @Test
    void rejectsInvalidRangesAndNegativeFees() {
        LocalTime time = LocalTime.of(6, 0);
        assertThrows(IllegalArgumentException.class, () -> new TollFeePeriodRule(null, time, 0));
        assertThrows(IllegalArgumentException.class, () -> new TollFeePeriodRule(time, null, 0));
        assertThrows(IllegalArgumentException.class, () -> new TollFeePeriodRule(time, time, 0));
        assertThrows(IllegalArgumentException.class, () -> new TollFeePeriodRule(time, time.minusHours(1), 0));
        assertThrows(IllegalArgumentException.class, () -> new TollFeePeriodRule(time, time.plusHours(1), -1));
    }
}
