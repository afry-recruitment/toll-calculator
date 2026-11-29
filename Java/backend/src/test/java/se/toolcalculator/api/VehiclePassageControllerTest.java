package se.toolcalculator.api;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.json.JsonMapper;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.autoconfigure.web.servlet.AutoConfigureMockMvc;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.http.MediaType;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.jdbc.core.JdbcTemplate;
import se.toolcalculator.repository.RegisteredVehicleRepository;

import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.delete;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest(properties = "spring.datasource.url=jdbc:h2:mem:passage-test;DB_CLOSE_DELAY=-1")
@AutoConfigureMockMvc
class VehiclePassageControllerTest {
    @Autowired
    private MockMvc mockMvc;

    @Autowired
    private RegisteredVehicleRepository vehicles;

    @Autowired
    private JdbcTemplate jdbc;

    private final JsonMapper json = JsonMapper.builder().build();

    @BeforeEach
    void reset() {
        vehicles.deleteAll();
        jdbc.update("DELETE FROM toll_daily_limit_history WHERE effective_date = '2024-02-06'");
    }

    @Test
    void savesListsCalculatesAndDeletesPassagesForTheSelectedVehicle() throws Exception {
        long first = register("ABC123");
        long second = register("DEF456");
        long later = addPassage(first, "2024-02-06T09:00");
        long earlier = addPassage(first, "2024-02-06T07:00");
        addPassage(second, "2024-02-06T15:00");

        mockMvc.perform(get("/api/vehicles/{id}/passages", first))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(2))
                .andExpect(jsonPath("$[0].id").value(earlier))
                .andExpect(jsonPath("$[0].passageTime").value("2024-02-06T07:00:00"))
                .andExpect(jsonPath("$[1].id").value(later));
        mockMvc.perform(get("/api/vehicles/{id}/passages", second))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(1));

        mockMvc.perform(post("/api/traffic-simulation")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"ABC123","passageTimes":["2024-02-06T07:00","2024-02-06T09:00"]}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.passageCount").value(2))
                .andExpect(jsonPath("$.totalFee").value(26));

        mockMvc.perform(delete("/api/vehicles/{vehicleId}/passages/{passageId}", second, earlier))
                .andExpect(status().isNotFound());
        mockMvc.perform(delete("/api/vehicles/{vehicleId}/passages/{passageId}", first, earlier))
                .andExpect(status().isNoContent());
        mockMvc.perform(get("/api/vehicles/{id}/passages", first))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(1))
                .andExpect(jsonPath("$[0].id").value(later));
    }

    @Test
    void validatesVehicleAndPassageAndRetainsPassagesWhenVehicleDeletionIsAttempted() throws Exception {
        long vehicle = register("ABC123");
        long passage = addPassage(vehicle, "2024-02-06T07:00");
        mockMvc.perform(post("/api/vehicles/{id}/passages", vehicle)
                        .contentType(MediaType.APPLICATION_JSON).content("{}"))
                .andExpect(status().isBadRequest());
        mockMvc.perform(get("/api/vehicles/{id}/passages", 999999))
                .andExpect(status().isNotFound());
        mockMvc.perform(post("/api/vehicles/{id}/passages", 999999)
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("{\"passageTime\":\"2024-02-06T07:00\"}"))
                .andExpect(status().isNotFound());

        mockMvc.perform(delete("/api/vehicles/{id}", vehicle)).andExpect(status().is4xxClientError());
        mockMvc.perform(get("/api/vehicles/{id}/passages", vehicle))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.length()").value(1))
                .andExpect(jsonPath("$[0].id").value(passage));
    }

    @Test
    void monthlySummaryIncludesPassageFeesDailyCapsAndSeparateMonths() throws Exception {
        long vehicle = register("ABC123");
        long other = register("DEF456");
        long first = addPassage(vehicle, "2024-02-06T06:00");
        addPassage(vehicle, "2024-02-06T06:30");
        addPassage(vehicle, "2024-02-06T07:00");
        addPassage(vehicle, "2024-02-06T09:00");
        addPassage(vehicle, "2024-02-07T07:00");
        addPassage(vehicle, "2024-02-10T07:00");
        addPassage(vehicle, "2024-03-01T07:00");
        addPassage(other, "2024-02-06T07:00");
        jdbc.update("INSERT INTO toll_daily_limit_history (effective_date, max_daily_fee) VALUES ('2024-02-06', 20)");

        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2024-02"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.month").value("2024-02"))
                .andExpect(jsonPath("$.totalFee").value(38))
                .andExpect(jsonPath("$.days.length()").value(3))
                .andExpect(jsonPath("$.days[0].date").value("2024-02-06"))
                .andExpect(jsonPath("$.days[0].totalFee").value(20))
                .andExpect(jsonPath("$.days[0].passages.length()").value(4))
                .andExpect(jsonPath("$.days[0].passages[0].id").value(first))
                .andExpect(jsonPath("$.days[0].passages[0].fee").value(8))
                .andExpect(jsonPath("$.days[0].passages[1].fee").value(13))
                .andExpect(jsonPath("$.days[0].passages[2].fee").value(18))
                .andExpect(jsonPath("$.days[1].totalFee").value(18))
                .andExpect(jsonPath("$.days[2].totalFee").value(0));
        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2024-03"))
                .andExpect(status().isOk()).andExpect(jsonPath("$.days.length()").value(1))
                .andExpect(jsonPath("$.totalFee").value(18));
        mockMvc.perform(delete("/api/vehicles/{id}/passages/{passage}", vehicle, first))
                .andExpect(status().isNoContent());
        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2024-02"))
                .andExpect(status().isOk()).andExpect(jsonPath("$.days[0].passages.length()").value(3));
        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2025-01"))
                .andExpect(status().isOk()).andExpect(jsonPath("$.days").isEmpty())
                .andExpect(jsonPath("$.totalFee").value(0));
        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2024-13"))
                .andExpect(status().isBadRequest());
        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", 999999).param("month", "2024-02"))
                .andExpect(status().isNotFound());
    }

    @Test
    void freePassageDoesNotStartIntervalInSummaryOrSimulation() throws Exception {
        long vehicle = register("ABC123");
        addPassage(vehicle, "2024-02-06T05:30");
        addPassage(vehicle, "2024-02-06T06:00");
        addPassage(vehicle, "2024-02-06T06:45");

        mockMvc.perform(get("/api/vehicles/{id}/passages/summary", vehicle).param("month", "2024-02"))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.totalFee").value(13))
                .andExpect(jsonPath("$.days[0].totalFee").value(13))
                .andExpect(jsonPath("$.days[0].passages.length()").value(3))
                .andExpect(jsonPath("$.days[0].passages[0].fee").value(0))
                .andExpect(jsonPath("$.days[0].passages[1].fee").value(8))
                .andExpect(jsonPath("$.days[0].passages[2].fee").value(13));

        mockMvc.perform(post("/api/traffic-simulation")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("""
                                {"registrationNumber":"ABC123","passageTimes":["2024-02-06T05:30","2024-02-06T06:00","2024-02-06T06:45"]}
                                """))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.totalFee").value(13));
    }

    private long register(String registration) throws Exception {
        String response = mockMvc.perform(post("/api/vehicles").contentType(MediaType.APPLICATION_JSON)
                        .content("{\"registrationNumber\":\"" + registration + "\",\"vehicleType\":\"CAR\"}"))
                .andExpect(status().isOk()).andReturn().getResponse().getContentAsString();
        return json.readTree(response).get("id").asLong();
    }

    private long addPassage(long vehicle, String time) throws Exception {
        String response = mockMvc.perform(post("/api/vehicles/{id}/passages", vehicle)
                        .contentType(MediaType.APPLICATION_JSON)
                        .content("{\"passageTime\":\"" + time + "\"}"))
                .andExpect(status().isOk()).andReturn().getResponse().getContentAsString();
        JsonNode node = json.readTree(response);
        return node.get("id").asLong();
    }
}
