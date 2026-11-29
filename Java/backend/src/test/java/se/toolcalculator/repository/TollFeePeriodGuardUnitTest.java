package se.toolcalculator.repository;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

import java.sql.Connection;
import java.sql.DatabaseMetaData;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.OffsetDateTime;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;

class TollFeePeriodGuardUnitTest {
    private TollFeePeriodGuard guard;
    private final OffsetDateTime validFrom = OffsetDateTime.parse("2024-01-01T00:00:00Z");

    @BeforeEach
    void setUp() throws SQLException {
        guard = new TollFeePeriodGuard();
        Connection connection = mock(Connection.class);
        DatabaseMetaData metadata = mock(DatabaseMetaData.class);
        ResultSet columns = mock(ResultSet.class);
        when(connection.getMetaData()).thenReturn(metadata);
        when(metadata.getColumns(null, "PUBLIC", "TOLL_FEE_PERIOD", null)).thenReturn(columns);
        when(columns.next()).thenReturn(true, true, true, false);
        when(columns.getString("COLUMN_NAME")).thenReturn("FEE", "valid_from", "archived_at");
        when(columns.getInt("ORDINAL_POSITION")).thenReturn(1, 2, 3);
        guard.init(connection, "PUBLIC", "guard", "TOLL_FEE_PERIOD", true, 0);
        verify(columns).close();
    }

    @Test
    void allowsArchivingOnceAndUnchangedRows() {
        Object[] original = {8, validFrom, null};
        Object[] archived = {8, validFrom, validFrom.plusDays(1)};
        assertDoesNotThrow(() -> guard.fire(null, original, original.clone()));
        assertDoesNotThrow(() -> guard.fire(null, original, archived));
        assertDoesNotThrow(() -> guard.fire(null, archived, archived.clone()));
    }

    @Test
    void blocksDeletionMutationAndInvalidArchiveChanges() {
        Object[] original = {8, validFrom, null};
        Object[] archived = {8, validFrom, validFrom.plusDays(1)};
        assertBlocked(original, null);
        assertBlocked(original, new Object[]{9, validFrom, null});
        assertBlocked(original, new Object[]{8, validFrom, validFrom.minusSeconds(1)});
        assertBlocked(archived, original);
        assertBlocked(archived, new Object[]{8, validFrom, validFrom.plusDays(2)});
    }

    @Test
    void failsInitializationWhenHistoricalColumnsAreMissing() throws SQLException {
        Connection connection = mock(Connection.class);
        DatabaseMetaData metadata = mock(DatabaseMetaData.class);
        ResultSet columns = mock(ResultSet.class);
        when(connection.getMetaData()).thenReturn(metadata);
        when(metadata.getColumns(null, "PUBLIC", "TOLL_FEE_PERIOD", null)).thenReturn(columns);
        SQLException error = assertThrows(SQLException.class,
                () -> new TollFeePeriodGuard().init(connection, "PUBLIC", "guard", "TOLL_FEE_PERIOD", true, 0));
        assertEquals("45000", error.getSQLState());
        verify(columns).close();
    }

    private void assertBlocked(Object[] oldRow, Object[] newRow) {
        SQLException error = assertThrows(SQLException.class, () -> guard.fire(null, oldRow, newRow));
        assertEquals("45000", error.getSQLState());
    }
}
