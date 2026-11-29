package se.toolcalculator.api;

import com.fasterxml.jackson.databind.json.JsonMapper;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.http.MediaType;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.jdbc.core.JdbcTemplate;
import se.toolcalculator.persistence.RegisteredVehicleRepository;
import se.toolcalculator.persistence.entity.TollFeePeriod;
import se.toolcalculator.persistence.TollFeePeriodRepository;
import se.toolcalculator.persistence.entity.TollSettings;
import se.toolcalculator.persistence.TollSettingsRepository;

import java.time.LocalTime;
import java.time.Instant;
import java.time.LocalDate;
import java.time.ZoneId;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.delete;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.put;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest(properties = "spring.datasource.url=jdbc:h2:mem:toll-admin-test;DB_CLOSE_DELAY=-1")
@AutoConfigureMockMvc
class TollAdministrationControllerTest {
    @Autowired
    private MockMvc mockMvc;

    @Autowired
    private TollFeePeriodRepository periods;

    @Autowired
    private TollSettingsRepository settings;

    @Autowired
    private RegisteredVehicleRepository vehicles;

    @Autowired
    private JdbcTemplate jdbc;

    @BeforeEach
    void resetConfiguration() {
        vehicles.deleteAll();
        jdbc.execute("TRUNCATE TABLE toll_fee_period");
        TollSettings tollSettings = settings.findById(1L).orElseGet(() -> new TollSettings(60));
        tollSettings.setMaxDailyFee(60);
        settings.save(tollSettings);
        jdbc.update("DELETE FROM toll_daily_limit_history");
        jdbc.update("INSERT INTO toll_daily_limit_history (effective_date, max_daily_fee) VALUES ('1900-01-01', 60)");
        jdbc.update("DELETE FROM vehicle_exemption_history");
        jdbc.update("UPDATE vehicle_type_exemption SET toll_free = (vehicle_type <> 'CAR')");
        jdbc.update("INSERT INTO vehicle_exemption_history (vehicle_type, valid_from, toll_free) "
                + "SELECT vehicle_type, TIMESTAMP WITH TIME ZONE '1900-01-01 00:00:00+00', toll_free FROM vehicle_type_exemption");
        Instant baseline = Instant.parse("1900-01-01T00:00:00Z");
        periods.save(new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 18, baseline));
        periods.save(new TollFeePeriod(LocalTime.of(9, 0), LocalTime.of(10, 0), 18, baseline));
        periods.save(new TollFeePeriod(LocalTime.of(15, 0), LocalTime.of(16, 0), 18, baseline));
    }

    @Test
    void savesMaximumDailyFee() throws Exception {
        mockMvc.perform(put("/api/admin/settings")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"maxDailyFee":25}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.maxDailyFee").value(25));

        mockMvc.perform(get("/api/admin/settings"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.maxDailyFee").value(25));
    }

    @Test
    void rejectsNegativeMaximumDailyFee() throws Exception {
        mockMvc.perform(put("/api/admin/settings")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"maxDailyFee":-1}
                                """))
                .andExpect(status().isBadRequest());
    }

    @Test
    void rejectsPeriodThatCrossesMidnight() throws Exception {
        mockMvc.perform(post("/api/admin/toll-periods")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"startTime":"23:00","stopTime":"01:00","fee":10}
                                """))
                .andExpect(status().isBadRequest());
    }

    @Test
    void rejectsPeriodWithStopTimeBeforeStartTime() throws Exception {
        mockMvc.perform(post("/api/admin/toll-periods")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"startTime":"10:00","stopTime":"09:00","fee":10}
                                """))
                .andExpect(status().isBadRequest());
    }

    @Test
    void rejectsPeriodWithEqualStartAndStopTimes() throws Exception {
        mockMvc.perform(post("/api/admin/toll-periods")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"startTime":"09:00","stopTime":"09:00","fee":10}
                                """))
                .andExpect(status().isBadRequest());
    }

    @Test
    void rejectsOverlappingPeriods() throws Exception {
        mockMvc.perform(post("/api/admin/toll-periods")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"startTime":"07:30","stopTime":"08:30","fee":10}
                                """))
                .andExpect(status().isBadRequest());
    }

    @Test
    void createsAndListsNonOverlappingPeriods() throws Exception {
        mockMvc.perform(post("/api/admin/toll-periods")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"startTime":"18:00","stopTime":"19:00","fee":8}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.startTime").value("18:00:00"))
                .andExpect(jsonPath("$.stopTime").value("19:00:00"))
                .andExpect(jsonPath("$.fee").value(8));

        mockMvc.perform(get("/api/admin/toll-periods"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$[3].startTime").value("18:00:00"));
    }

    @Test
    void registersVehicleAndUsesItInSimulationWithDailyCap() throws Exception {
        mockMvc.perform(post("/api/vehicles")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"abc123","vehicleType":"CAR"}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.registrationNumber").value("ABC123"));

        mockMvc.perform(put("/api/admin/settings")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"maxDailyFee":20}
                                """))
                .andExpect(status().isOk());

        mockMvc.perform(post("/api/traffic-simulation")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"ABC123","passageTimes":[
                                  "2024-02-06T07:00",
                                  "2024-02-06T09:00",
                                  "2024-02-06T15:00",
                                  "2024-02-07T07:00"
                                ]}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.registrationNumber").value("ABC123"))
                .andExpect(jsonPath("$.passageCount").value(4))
                .andExpect(jsonPath("$.totalFee").value(72));
    }

    @Test
    void simulationRejectsUnregisteredVehicle() throws Exception {
        mockMvc.perform(post("/api/traffic-simulation")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"NOPE99","passageTimes":["2024-02-06T07:00"]}
                                """))
                .andExpect(status().isNotFound());
    }

    @Test
    void rejectsDuplicateRegistrationNumbers() throws Exception {
        String request = """
                {"registrationNumber":"ABC123","vehicleType":"CAR"}
                """;
        mockMvc.perform(post("/api/vehicles")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(request))
                .andExpect(status().isOk());

        mockMvc.perform(post("/api/vehicles")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(request))
                .andExpect(status().isConflict());
    }

    @Test
    void archivedPeriodRemainsHistoricalAndReplacementOnlyAppliesAfterCreation() throws Exception {
        mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"ABC123\",\"vehicleType\":\"CAR\"}"))
                .andExpect(status().isOk());
        long id = periods.findAllByOrderByStartTimeAsc().get(0).getId();
        simulateFee("ABC123", "2024-02-06T07:00", 18);

        mockMvc.perform(post("/api/admin/toll-periods/{id}/archive", id))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.archivedAt").isNotEmpty())
                .andExpect(jsonPath("$.fee").value(18));
        mockMvc.perform(post("/api/admin/toll-periods/{id}/archive", id))
                .andExpect(status().isConflict());
        mockMvc.perform(post("/api/admin/toll-periods").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"startTime\":\"07:00\",\"stopTime\":\"08:00\",\"fee\":25}"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.createdAt").isNotEmpty());
        mockMvc.perform(delete("/api/admin/toll-periods/{id}", id)).andExpect(status().is4xxClientError());
        mockMvc.perform(put("/api/admin/toll-periods/{id}", id).contentType(MediaType.APPLICATION_JSON)
                        .content("{\"startTime\":\"07:00\",\"stopTime\":\"08:00\",\"fee\":3}"))
                .andExpect(status().is4xxClientError());
        simulateFee("ABC123", "2024-02-06T07:00", 18);
        simulateFee("ABC123", "2099-02-03T07:00", 25);
        mockMvc.perform(get("/api/admin/toll-periods"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(4));
    }

    @Test
    void changedDailyLimitStartsNextSwedishDay() throws Exception {
        mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"ABC123\",\"vehicleType\":\"CAR\"}"))
                .andExpect(status().isOk());
        mockMvc.perform(put("/api/admin/settings").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"maxDailyFee\":5}"))
                .andExpect(status().isOk());
        simulateFee("ABC123", "2024-02-06T07:00", 18);
        simulateFee("ABC123", "2099-02-03T07:00", 5);
        assertEquals(5, jdbc.queryForObject("SELECT max_daily_fee FROM toll_daily_limit_history WHERE effective_date = ?",
                Integer.class, LocalDate.now(ZoneId.of("Europe/Stockholm")).plusDays(1)));
    }

    @Test
    void appliesHistoricalBoundariesToEveryPassageAndKeepsHourlyRule() throws Exception {
        mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"ABC123\",\"vehicleType\":\"CAR\"}"))
                .andExpect(status().isOk());
        long id = periods.findAllByOrderByStartTimeAsc().get(0).getId();
        jdbc.update("UPDATE toll_fee_period SET archived_at = TIMESTAMP WITH TIME ZONE '2024-02-06 06:30:00+00' WHERE id = ?", id);
        jdbc.update("INSERT INTO toll_fee_period (start_time, stop_time, fee, created_at, valid_from) "
                + "VALUES ('07:00', '08:00', 25, TIMESTAMP WITH TIME ZONE '2024-02-06 06:30:00+00', "
                + "TIMESTAMP WITH TIME ZONE '2024-02-06 06:30:00+00')");
        simulateFee("ABC123", "2024-02-06T07:29", 18);
        simulateFee("ABC123", "2024-02-06T07:30", 25);
        mockMvc.perform(post("/api/traffic-simulation").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"ABC123\","
                                + "\"passageTimes\":[\"2024-02-06T07:29\",\"2024-02-06T07:30\"]}"))
                .andExpect(status().isOk()).andExpect(jsonPath("$.totalFee").value(25));
        jdbc.update("INSERT INTO vehicle_exemption_history (vehicle_type, valid_from, toll_free) "
                + "VALUES ('CAR', TIMESTAMP WITH TIME ZONE '2024-02-06 06:30:00+00', TRUE)");
        simulateFee("ABC123", "2024-02-06T07:29", 18);
        simulateFee("ABC123", "2024-02-06T07:30", 0);
    }

    @Test
    void dailyLimitHistoryIsAppliedSeparatelyAtSwedishDayBoundary() throws Exception {
        mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"ABC123\",\"vehicleType\":\"CAR\"}"))
                .andExpect(status().isOk());
        jdbc.update("INSERT INTO toll_daily_limit_history (effective_date, max_daily_fee) VALUES ('2024-02-07', 20)");
        mockMvc.perform(post("/api/traffic-simulation").contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"ABC123","passageTimes":[
                                  "2024-02-06T07:00","2024-02-06T09:00",
                                  "2024-02-07T07:00","2024-02-07T09:00"]}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.totalFee").value(56));
    }

    @Test
    void exemptionIsConfigurablePerTypeAndAppliedToSimulation() throws Exception {
        mockMvc.perform(get("/api/admin/vehicle-type-exemptions"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(7));
        for (String registration : new String[]{"ABC123", "DEF456"}) {
            mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                            .content("{\"registrationNumber\":\"" + registration + "\",\"vehicleType\":\"CAR\"}"))
                    .andExpect(status().isOk());
        }
        mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"MOTO1\",\"vehicleType\":\"MOTORBIKE\"}"))
                .andExpect(status().isOk());
        try {
            simulateFee("ABC123", "2024-02-06T07:00", 18);
            simulateFee("MOTO1", "2024-02-06T07:00", 0);
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/CAR")
                            .contentType(MediaType.APPLICATION_JSON).content("{\"tollFree\":true}"))
                    .andExpect(status().isOk())
                    .andExpect(jsonPath("$.tollFree").value(true));
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/MOTORBIKE")
                            .contentType(MediaType.APPLICATION_JSON).content("{\"tollFree\":false}"))
                    .andExpect(status().isOk());
            simulateFee("ABC123", "2024-02-06T07:00", 18);
            simulateFee("ABC123", "2099-02-03T07:00", 0);
            simulateFee("DEF456", "2099-02-03T07:00", 0);
            simulateFee("MOTO1", "2099-02-03T07:00", 18);
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/INVALID")
                            .contentType(MediaType.APPLICATION_JSON).content("{\"tollFree\":true}"))
                    .andExpect(status().isBadRequest());
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/CAR")
                            .contentType(MediaType.APPLICATION_JSON).content("{}"))
                    .andExpect(status().isBadRequest());
        } finally {
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/CAR")
                    .contentType(MediaType.APPLICATION_JSON).content("{\"tollFree\":false}"));
            mockMvc.perform(put("/api/admin/vehicle-type-exemptions/MOTORBIKE")
                    .contentType(MediaType.APPLICATION_JSON).content("{\"tollFree\":true}"));
        }
    }

    private void simulateFee(String registration, String passageTime, int expectedFee) throws Exception {
        mockMvc.perform(post("/api/traffic-simulation")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"" + registration
                                + "\",\"passageTimes\":[\"" + passageTime + "\"]}"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.totalFee").value(expectedFee));
    }

    @Test
    void deletingRegisteredVehicleIsNotSupported() throws Exception {
        String response = mockMvc.perform(post("/api/vehicles")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"ABC123","vehicleType":"CAR"}
                                """))
                .andExpect(status().isOk())
                .andReturn()
                .getResponse()
                .getContentAsString();
        long id = JsonMapper.builder().build()
                .readTree(response).get("id").asLong();

        mockMvc.perform(delete("/api/vehicles/{id}", id))
                .andExpect(status().is4xxClientError());
        mockMvc.perform(get("/api/vehicles"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$[0].registrationNumber").value("ABC123"));
    }
}
