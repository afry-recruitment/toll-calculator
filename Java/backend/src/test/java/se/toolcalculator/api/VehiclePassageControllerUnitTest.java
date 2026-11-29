package se.toolcalculator.api;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.api.VehiclePassageController.MonthlySummary;
import se.toolcalculator.api.VehiclePassageController.PassageRequest;
import se.toolcalculator.repository.RegisteredVehicleRepository;
import se.toolcalculator.repository.VehiclePassageRepository;
import se.toolcalculator.repository.entity.RegisteredVehicle;
import se.toolcalculator.repository.entity.VehiclePassage;
import se.toolcalculator.service.TrafficSimulationService;
import se.toolcalculator.service.TrafficSimulationService.Calculation;
import se.toolcalculator.service.TrafficSimulationService.DayFee;
import se.toolcalculator.service.TrafficSimulationService.PassageFee;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.verifyNoInteractions;
import static org.mockito.Mockito.when;
import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.NOT_FOUND;
import static se.toolcalculator.domain.VehicleType.CAR;

@ExtendWith(MockitoExtension.class)
class VehiclePassageControllerUnitTest {
    @Mock private RegisteredVehicleRepository vehicles;
    @Mock private VehiclePassageRepository passages;
    @Mock private TrafficSimulationService simulation;
    private VehiclePassageController controller;
    private final RegisteredVehicle car = new RegisteredVehicle("ABC123", CAR);

    @BeforeEach
    void setUp() {
        controller = new VehiclePassageController(vehicles, passages, simulation);
    }

    @ParameterizedTest
    @ValueSource(strings = {"2024-13", "1899-12", "2024-2", "invalid"})
    void rejectsInvalidMonths(String month) {
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> controller.summary(1L, month)).getStatusCode());
        verifyNoInteractions(vehicles, passages, simulation);
    }

    @Test
    void summaryUsesMonthBoundariesAndMapsDuplicatePassages() {
        LocalDateTime time = LocalDateTime.parse("2024-02-06T07:00");
        VehiclePassage first = mock(VehiclePassage.class);
        VehiclePassage second = mock(VehiclePassage.class);
        when(first.getId()).thenReturn(10L);
        when(second.getId()).thenReturn(11L);
        when(first.getPassageTime()).thenReturn(time);
        when(second.getPassageTime()).thenReturn(time);
        when(vehicles.findById(1L)).thenReturn(Optional.of(car));
        when(passages.findByVehicleIdAndPassageTimeGreaterThanEqualAndPassageTimeLessThanOrderByPassageTimeAscIdAsc(
                1L, LocalDateTime.parse("2024-02-01T00:00"), LocalDateTime.parse("2024-03-01T00:00")))
                .thenReturn(List.of(first, second));
        when(simulation.calculate(car, List.of(time, time))).thenReturn(
                new Calculation(List.of(new DayFee(LocalDate.parse("2024-02-06"), 18,
                        List.of(new PassageFee(time, 18), new PassageFee(time, 18)))), 18));

        MonthlySummary summary = controller.summary(1L, "2024-02");
        assertEquals(18, summary.totalFee());
        assertEquals(List.of(10L, 11L), summary.days().get(0).passages().stream().map(p -> p.id()).toList());
        assertEquals(List.of(18, 18), summary.days().get(0).passages().stream().map(p -> p.fee()).toList());
    }

    @Test
    void createsListsAndDeletesOnlyPassagesForSelectedVehicle() {
        LocalDateTime time = LocalDateTime.parse("2024-02-06T07:00");
        VehiclePassage passage = new VehiclePassage(car, time);
        when(vehicles.findById(1L)).thenReturn(Optional.of(car));
        when(passages.save(any(VehiclePassage.class))).thenReturn(passage);
        when(passages.findByVehicleIdOrderByPassageTimeAscIdAsc(1L)).thenReturn(List.of(passage));
        when(passages.findByIdAndVehicleId(7L, 1L)).thenReturn(Optional.of(passage));
        assertEquals(time, controller.create(1L, new PassageRequest(time)).passageTime());
        assertEquals(time, controller.list(1L).get(0).passageTime());
        controller.delete(1L, 7L);
        verify(passages).delete(passage);
        assertEquals(NOT_FOUND, assertThrows(ResponseStatusException.class, () -> controller.delete(2L, 7L)).getStatusCode());
        assertEquals(NOT_FOUND, assertThrows(ResponseStatusException.class, () -> controller.list(2L)).getStatusCode());
    }
}
