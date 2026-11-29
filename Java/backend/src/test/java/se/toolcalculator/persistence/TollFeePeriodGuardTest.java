package se.toolcalculator.persistence;

import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.dao.DataAccessException;
import org.springframework.jdbc.core.JdbcTemplate;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

@SpringBootTest(properties = "spring.datasource.url=jdbc:h2:mem:period-guard-test;DB_CLOSE_DELAY=-1")
class TollFeePeriodGuardTest {
    @Autowired
    private JdbcTemplate jdbc;

    @Test
    void blocksDeletionAndMutationButAllowsOneWayArchiving() {
        jdbc.update("INSERT INTO toll_fee_period (start_time, stop_time, fee, created_at, valid_from) "
                + "VALUES ('21:00', '22:00', 8, TIMESTAMP WITH TIME ZONE '2024-01-01 00:00:00+00', "
                + "TIMESTAMP WITH TIME ZONE '2024-01-01 00:00:00+00')");
        long id = jdbc.queryForObject("SELECT id FROM toll_fee_period WHERE start_time = '21:00'", Long.class);

        assertBlocked("DELETE FROM toll_fee_period WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET fee = 9 WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET start_time = '20:00' WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET stop_time = '23:00' WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET created_at = NULL WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET valid_from = TIMESTAMP WITH TIME ZONE '2020-01-01 00:00:00+00' WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET id = 99999 WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET archived_at = TIMESTAMP WITH TIME ZONE '2020-01-01 00:00:00+00' WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET fee = 9, archived_at = CURRENT_TIMESTAMP WHERE id = ?", id);

        assertEquals(1, jdbc.update("UPDATE toll_fee_period SET archived_at = CURRENT_TIMESTAMP WHERE id = ?", id));
        assertBlocked("UPDATE toll_fee_period SET archived_at = NULL WHERE id = ?", id);
        assertBlocked("UPDATE toll_fee_period SET archived_at = TIMESTAMP WITH TIME ZONE '2025-01-01 00:00:00+00' WHERE id = ?", id);
        assertBlocked("DELETE FROM toll_fee_period WHERE id = ?", id);
        assertEquals(8, jdbc.queryForObject("SELECT fee FROM toll_fee_period WHERE id = ?", Integer.class, id));
    }

    private void assertBlocked(String sql, long id) {
        DataAccessException failure = assertThrows(DataAccessException.class, () -> jdbc.update(sql, id));
        assertTrue(failure.getMostSpecificCause().getMessage().contains(
                "Tullavgiftsperioder kan aldrig tas bort eller ändras, utan bara arkiveras."));
    }
}
