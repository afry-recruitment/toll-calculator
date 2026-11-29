package se.toolcalculator.repository;

import liquibase.integration.spring.SpringLiquibase;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.springframework.dao.DataAccessException;
import org.springframework.core.io.DefaultResourceLoader;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.jdbc.datasource.DriverManagerDataSource;
import se.toolcalculator.domain.TollFeePeriodRule;

import javax.sql.DataSource;
import java.nio.file.Path;
import java.time.LocalTime;
import java.time.OffsetDateTime;
import java.util.List;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

class LiquibaseMigrationTest {
    @Test
    void createsSchemaAndDefaultScheduleForNewDatabase() throws Exception {
        DataSource dataSource = newDatabase();
        migrate(dataSource);
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);

        assertEquals(6, jdbc.queryForObject("SELECT datetime_precision FROM information_schema.columns "
                + "WHERE table_name = 'TOLL_FEE_PERIOD' AND column_name = 'START_TIME'", Integer.class));
        assertEquals(6, jdbc.queryForObject("SELECT datetime_precision FROM information_schema.columns "
                + "WHERE table_name = 'TOLL_FEE_PERIOD' AND column_name = 'STOP_TIME'", Integer.class));
        assertEquals(OffsetDateTime.parse("1900-01-01T00:00:00Z").toInstant(),
                jdbc.queryForObject("SELECT valid_from FROM toll_fee_period WHERE start_time = '06:00'", OffsetDateTime.class).toInstant());
        assertEquals(60, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        List<TollFeePeriodRule> expected = List.of(
                new TollFeePeriodRule(LocalTime.of(6, 0), LocalTime.of(6, 30), 8),
                new TollFeePeriodRule(LocalTime.of(6, 30), LocalTime.of(7, 0), 13),
                new TollFeePeriodRule(LocalTime.of(7, 0), LocalTime.of(8, 0), 18),
                new TollFeePeriodRule(LocalTime.of(8, 0), LocalTime.of(8, 30), 13),
                new TollFeePeriodRule(LocalTime.of(8, 30), LocalTime.of(15, 0), 8),
                new TollFeePeriodRule(LocalTime.of(15, 0), LocalTime.of(15, 30), 13),
                new TollFeePeriodRule(LocalTime.of(15, 30), LocalTime.of(17, 0), 18),
                new TollFeePeriodRule(LocalTime.of(17, 0), LocalTime.of(18, 0), 13),
                new TollFeePeriodRule(LocalTime.of(18, 0), LocalTime.of(18, 30), 8));
        List<TollFeePeriodRule> actual = jdbc.query(
                "SELECT start_time, stop_time, fee FROM toll_fee_period ORDER BY start_time",
                (rs, row) -> new TollFeePeriodRule(
                        rs.getTime("start_time").toLocalTime(),
                        rs.getTime("stop_time").toLocalTime(), rs.getInt("fee")));
        assertEquals(expected, actual);
        assertEquals(8, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog", Integer.class));
        assertEquals(8, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog WHERE author = 'Viggo Ahl'", Integer.class));

        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES (?, ?)", "ABC123", "CAR");
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM registered_vehicle WHERE id IS NOT NULL", Integer.class));
        jdbc.update("INSERT INTO vehicle_passage (vehicle_id, passage_time) "
                + "SELECT id, '2024-02-06 07:00:00' FROM registered_vehicle WHERE registration_number = 'ABC123'");
        assertEquals(7, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_type_exemption", Integer.class));
        assertEquals(false, jdbc.queryForObject(
                "SELECT toll_free FROM vehicle_type_exemption WHERE vehicle_type = 'CAR'", Boolean.class));
        assertEquals(6, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_type_exemption WHERE toll_free", Integer.class));
        jdbc.update("UPDATE vehicle_type_exemption SET toll_free = TRUE WHERE vehicle_type = 'CAR'");

        jdbc.update("UPDATE toll_settings SET max_daily_fee = 35 WHERE id = 1");
        jdbc.execute("TRUNCATE TABLE toll_fee_period");
        jdbc.update("INSERT INTO toll_fee_period (start_time, stop_time, fee) VALUES ('09:00:00.123456', '10:00:00', 42)");
        migrate(dataSource);
        assertEquals(true, jdbc.queryForObject(
                "SELECT toll_free FROM vehicle_type_exemption WHERE vehicle_type = 'CAR'", Boolean.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_passage", Integer.class));
        assertEquals(35, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period", Integer.class));
        assertEquals(LocalTime.of(9, 0, 0, 123456000), jdbc.queryForObject(
                "SELECT start_time FROM toll_fee_period", (rs, row) -> rs.getObject(1, LocalTime.class)));
    }

    @Test
    void adoptsExistingSchemaAndPreservesChangesOnRestart() throws Exception {
        DataSource dataSource = newDatabase();
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        createLegacySchema(jdbc);
        jdbc.update("INSERT INTO toll_settings (id, max_daily_fee) VALUES (1, 25)");
        jdbc.update("INSERT INTO toll_fee_period (start_time, stop_time, fee) VALUES ('09:00:00', '10:00:00', 42)");
        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES ('ABC123', 'CAR')");

        migrate(dataSource);
        migrate(dataSource);

        assertEquals(25, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period", Integer.class));
        assertEquals(42, jdbc.queryForObject("SELECT fee FROM toll_fee_period", Integer.class));
        assertEquals("ABC123", jdbc.queryForObject("SELECT registration_number FROM registered_vehicle", String.class));
        assertEquals(8, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog", Integer.class));
        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES ('DEF456', 'CAR')");
        assertEquals(2, jdbc.queryForObject("SELECT COUNT(DISTINCT id) FROM registered_vehicle", Integer.class));
    }

    @Test
    void doesNotRestoreIntentionallyDeletedPeriods() throws Exception {
        DataSource dataSource = newDatabase();
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        createLegacySchema(jdbc);
        jdbc.update("INSERT INTO toll_settings (id, max_daily_fee) VALUES (1, 30)");

        migrate(dataSource);
        migrate(dataSource);

        assertEquals(30, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        assertEquals(0, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period", Integer.class));
    }

    @Test
    void upgradesDatabaseWithExistingLiquibaseHistory() throws Exception {
        DataSource dataSource = newDatabase();
        migrateLegacy(dataSource);
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        jdbc.execute("DROP TRIGGER protect_toll_period_history");
        jdbc.update("DELETE FROM databasechangelog WHERE id = '8-protect-toll-period-history'");
        jdbc.execute("DROP TABLE vehicle_exemption_history");
        jdbc.execute("DROP TABLE toll_daily_limit_history");
        jdbc.execute("ALTER TABLE toll_fee_period DROP COLUMN created_at");
        jdbc.execute("ALTER TABLE toll_fee_period DROP COLUMN valid_from");
        jdbc.execute("ALTER TABLE toll_fee_period DROP COLUMN archived_at");
        jdbc.update("DELETE FROM databasechangelog WHERE id = '7-historical-toll-rules'");
        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES ('ABC123', 'CAR')");
        jdbc.update("INSERT INTO vehicle_passage (vehicle_id, passage_time) "
                + "SELECT id, '2024-02-06 07:00:00' FROM registered_vehicle WHERE registration_number = 'ABC123'");
        jdbc.update("UPDATE toll_settings SET max_daily_fee = 25 WHERE id = 1");

        migrate(dataSource);

        assertEquals(14, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog", Integer.class));
        assertEquals(6, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog WHERE author = 'Viggo Ahl' AND exectype = 'MARK_RAN'", Integer.class));
        assertEquals(2, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog WHERE author = 'Viggo Ahl' AND exectype = 'EXECUTED'", Integer.class));
        assertEquals(7, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_type_exemption", Integer.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_passage", Integer.class));
        assertEquals(25, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
    }

    @Test
    void adoptsCompletedYamlFixtureWithoutReapplyingChangesOrLosingData() throws Exception {
        DataSource dataSource = newDatabase();
        migrateLegacy(dataSource);
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES ('ABC123', 'CAR')");
        jdbc.update("INSERT INTO vehicle_passage (vehicle_id, passage_time) "
                + "SELECT id, '2024-02-06 07:00:00' FROM registered_vehicle WHERE registration_number = 'ABC123'");
        jdbc.update("UPDATE toll_settings SET max_daily_fee = 25 WHERE id = 1");
        jdbc.update("UPDATE toll_fee_period SET archived_at = TIMESTAMP WITH TIME ZONE '2025-01-01 00:00:00+00' WHERE start_time = '06:00'");

        migrate(dataSource);
        migrate(dataSource);

        assertEquals(16, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog", Integer.class));
        assertEquals(8, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog WHERE author = 'Viggo Ahl' AND exectype = 'MARK_RAN'", Integer.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM vehicle_passage", Integer.class));
        assertEquals(25, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        assertEquals(9, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period", Integer.class));
        assertEquals(1, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period WHERE archived_at IS NOT NULL", Integer.class));
        assertThrows(DataAccessException.class, () -> jdbc.update("DELETE FROM toll_fee_period WHERE start_time = '06:00'"));
    }

    @Test
    void acceptsChecksumsFromPreviouslyAppliedXmlChangesets() throws Exception {
        DataSource dataSource = newDatabase();
        migrate(dataSource);
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        jdbc.update("UPDATE databasechangelog SET md5sum = ? WHERE id = ?", "9:cbd510453ca1a7c1342730a42626a5db", "2-create-toll-fee-period");
        jdbc.update("UPDATE databasechangelog SET md5sum = ? WHERE id = ?", "9:a090512f3d82217f931b4238da4215d4", "4-default-toll-data");
        jdbc.update("UPDATE databasechangelog SET md5sum = ? WHERE id = ?", "9:0ba0bd0c10e5b0fa1a73c5984ae4a74a", "6-vehicle-type-exemptions");
        jdbc.update("UPDATE databasechangelog SET md5sum = ? WHERE id = ?", "9:accf8d232e691956b0bca80fb750c283", "7-historical-toll-rules");
        jdbc.update("UPDATE toll_settings SET max_daily_fee = 35 WHERE id = 1");

        migrate(dataSource);

        assertEquals(8, jdbc.queryForObject("SELECT COUNT(*) FROM databasechangelog", Integer.class));
        assertEquals(35, jdbc.queryForObject("SELECT max_daily_fee FROM toll_settings WHERE id = 1", Integer.class));
        assertEquals(9, jdbc.queryForObject("SELECT COUNT(*) FROM toll_fee_period", Integer.class));
        assertThrows(DataAccessException.class, () -> jdbc.update("DELETE FROM toll_fee_period WHERE start_time = '06:00'"));
    }

    @Test
    void reopensFileDatabaseWithRepositoryTrigger(@TempDir Path tempDir) throws Exception {
        String url = "jdbc:h2:file:" + tempDir.resolve("toll-calculator").toAbsolutePath();
        DataSource dataSource = new DriverManagerDataSource(url, "sa", "");
        migrate(dataSource);
        JdbcTemplate jdbc = new JdbcTemplate(dataSource);
        jdbc.update("INSERT INTO registered_vehicle (registration_number, vehicle_type) VALUES ('ABC123', 'CAR')");

        DataSource reopened = new DriverManagerDataSource(url, "sa", "");
        migrate(reopened);
        JdbcTemplate reopenedJdbc = new JdbcTemplate(reopened);
        assertEquals(1, reopenedJdbc.queryForObject("SELECT COUNT(*) FROM registered_vehicle WHERE registration_number = 'ABC123'", Integer.class));
        assertThrows(DataAccessException.class,
                () -> reopenedJdbc.update("DELETE FROM toll_fee_period WHERE start_time = '06:00'"));
    }

    private static DataSource newDatabase() {
        return new DriverManagerDataSource("jdbc:h2:mem:" + UUID.randomUUID() + ";DB_CLOSE_DELAY=-1", "sa", "");
    }

    private static void migrate(DataSource dataSource) throws Exception {
        SpringLiquibase liquibase = new SpringLiquibase();
        liquibase.setDataSource(dataSource);
        liquibase.setResourceLoader(new DefaultResourceLoader());
        liquibase.setChangeLog("classpath:db/changelog/db.changelog-master.xml");
        liquibase.afterPropertiesSet();
    }

    private static void migrateLegacy(DataSource dataSource) throws Exception {
        SpringLiquibase liquibase = new SpringLiquibase();
        liquibase.setDataSource(dataSource);
        liquibase.setChangeLog("classpath:db/changelog/db.changelog-master.yaml");
        liquibase.afterPropertiesSet();
    }

    private static void createLegacySchema(JdbcTemplate jdbc) {
        jdbc.execute("CREATE TABLE toll_settings (id BIGINT PRIMARY KEY, max_daily_fee INTEGER NOT NULL)");
        jdbc.execute("CREATE TABLE toll_fee_period (id BIGINT GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY, "
                + "start_time TIME(6) NOT NULL, stop_time TIME(6) NOT NULL, fee INTEGER NOT NULL)");
        jdbc.execute("CREATE TABLE registered_vehicle (id BIGINT GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY, "
                + "registration_number VARCHAR(12) NOT NULL UNIQUE, vehicle_type VARCHAR(20) NOT NULL)");
    }
}
