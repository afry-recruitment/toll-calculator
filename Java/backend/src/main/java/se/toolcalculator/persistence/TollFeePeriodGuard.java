package se.toolcalculator.persistence;

import org.h2.api.Trigger;

import java.sql.Connection;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.time.OffsetDateTime;
import java.util.Objects;

public class TollFeePeriodGuard implements Trigger {
    private static final String MESSAGE = "Tullavgiftsperioder kan aldrig tas bort eller ändras, utan bara arkiveras.";
    private int archivedAtIndex = -1;
    private int validFromIndex = -1;

    @Override
    public void init(Connection connection, String schemaName, String triggerName, String tableName,
                     boolean before, int type) throws SQLException {
        try (ResultSet columns = connection.getMetaData().getColumns(null, schemaName, tableName, null)) {
            while (columns.next()) {
                String name = columns.getString("COLUMN_NAME");
                int index = columns.getInt("ORDINAL_POSITION") - 1;
                if ("ARCHIVED_AT".equalsIgnoreCase(name)) {
                    archivedAtIndex = index;
                } else if ("VALID_FROM".equalsIgnoreCase(name)) {
                    validFromIndex = index;
                }
            }
        }
        if (archivedAtIndex < 0 || validFromIndex < 0) {
            throw new SQLException("Tullavgiftsperiodens historikkolumner saknas.", "45000");
        }
    }

    @Override
    public void fire(Connection connection, Object[] oldRow, Object[] newRow) throws SQLException {
        if (newRow == null) {
            throw new SQLException(MESSAGE, "45000");
        }
        for (int i = 0; i < oldRow.length; i++) {
            if (i != archivedAtIndex && !Objects.equals(oldRow[i], newRow[i])) {
                throw new SQLException(MESSAGE, "45000");
            }
        }
        Object previous = oldRow[archivedAtIndex];
        Object next = newRow[archivedAtIndex];
        if (Objects.equals(previous, next)) {
            return;
        }
        if (previous != null || next == null
                || ((OffsetDateTime) next).toInstant().isBefore(((OffsetDateTime) oldRow[validFromIndex]).toInstant())) {
            throw new SQLException(MESSAGE, "45000");
        }
    }
}
