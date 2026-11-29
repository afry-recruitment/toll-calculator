package se.toolcalculator.api;

import org.junit.jupiter.api.Test;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.api.TrafficSimulationController.SimulationRequest;
import se.toolcalculator.service.TrafficSimulationService;
import se.toolcalculator.service.TrafficSimulationService.SimulationResult;

import java.time.LocalDateTime;
import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertSame;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;
import static org.springframework.http.HttpStatus.BAD_REQUEST;

class TrafficSimulationControllerUnitTest {
    @Test
    void delegatesSimulationAndRejectsNullRequest() {
        TrafficSimulationService service = mock(TrafficSimulationService.class);
        TrafficSimulationController controller = new TrafficSimulationController(service);
        List<LocalDateTime> times = List.of(LocalDateTime.parse("2024-02-06T07:00"));
        SimulationResult expected = new SimulationResult("ABC123", "CAR", 1, 18);
        when(service.simulate("ABC123", times)).thenReturn(expected);

        assertSame(expected, controller.simulate(new SimulationRequest("ABC123", times)));
        verify(service).simulate("ABC123", times);
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> controller.simulate(null)).getStatusCode());
    }
}
