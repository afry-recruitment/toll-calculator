package se.toolcalculator.service;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.repository.RegisteredVehicleRepository;
import se.toolcalculator.repository.TollDailyLimitHistoryRepository;
import se.toolcalculator.repository.TollFeePeriodRepository;
import se.toolcalculator.repository.VehicleExemptionHistoryRepository;
import se.toolcalculator.repository.entity.RegisteredVehicle;
import se.toolcalculator.repository.entity.TollDailyLimitHistory;
import se.toolcalculator.repository.entity.TollFeePeriod;
import se.toolcalculator.repository.entity.VehicleExemptionHistory;
import se.toolcalculator.service.TrafficSimulationService.Calculation;
import se.toolcalculator.service.TrafficSimulationService.SimulationResult;

import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.LocalTime;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.ArgumentMatchers.eq;
import static org.mockito.Mockito.verifyNoInteractions;
import static org.mockito.Mockito.when;
import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.NOT_FOUND;
import static se.toolcalculator.domain.VehicleType.CAR;

@ExtendWith(MockitoExtension.class)
class TrafficSimulationServiceTest {
    @Mock private RegisteredVehicleRepository vehicles;
    @Mock private TollFeePeriodRepository periods;
    @Mock private TollDailyLimitHistoryRepository limits;
    @Mock private VehicleExemptionHistoryRepository exemptions;
    private TrafficSimulationService service;
    private final RegisteredVehicle car = new RegisteredVehicle("ABC123", CAR);

    @BeforeEach
    void setUp() {
        service = new TrafficSimulationService(vehicles, periods, limits, exemptions);
    }

    @Test
    void appliesHistoricalRatesExemptionsAndDailyLimits() {
        Instant baseline = Instant.parse("1900-01-01T00:00:00Z");
        TollFeePeriod old = new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 18, baseline);
        old.archive(Instant.parse("2024-02-06T06:30:00Z"));
        TollFeePeriod replacement = new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 25,
                Instant.parse("2024-02-06T06:30:00Z"));
        when(periods.findAllByOrderByStartTimeAsc()).thenReturn(List.of(old, replacement));
        when(exemptions.findFirstByVehicleTypeAndValidFromLessThanEqualOrderByValidFromDescIdDesc(eq(CAR), any()))
                .thenAnswer(invocation -> Optional.of(new VehicleExemptionHistory(CAR, baseline,
                        ((Instant) invocation.getArgument(1)).isAfter(Instant.parse("2024-02-07T00:00:00Z")))));
        when(limits.findFirstByEffectiveDateLessThanEqualOrderByEffectiveDateDesc(any()))
                .thenAnswer(invocation -> Optional.of(new TollDailyLimitHistory(invocation.getArgument(0), 20)));

        Calculation result = service.calculate(car, List.of(
                LocalDateTime.parse("2024-02-07T07:00"),
                LocalDateTime.parse("2024-02-06T07:29"),
                LocalDateTime.parse("2024-02-06T07:30")));

        assertEquals(20, result.totalFee());
        assertEquals(LocalDate.parse("2024-02-06"), result.days().get(0).date());
        assertEquals(List.of(18, 25), result.days().get(0).passages().stream().map(p -> p.fee()).toList());
        assertEquals(20, result.days().get(0).totalFee());
        assertEquals(0, result.days().get(1).totalFee());
    }

    @Test
    void validatesSimulationInputAndUnknownVehicle() {
        ResponseStatusException missing = assertThrows(ResponseStatusException.class,
                () -> service.simulate("MISSING", List.of(LocalDateTime.now())));
        assertEquals(NOT_FOUND, missing.getStatusCode());
        when(vehicles.findByRegistrationNumber("ABC123")).thenReturn(Optional.of(car));
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.simulate("ABC123", List.of())).getStatusCode());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.simulate("ABC123", null)).getStatusCode());
        verifyNoInteractions(exemptions, limits);
    }

    @Test
    void rejectsNullPassageAndMissingHistoricalRules() {
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.calculate(car, Arrays.asList((LocalDateTime) null))).getStatusCode());
        LocalDateTime time = LocalDateTime.parse("2024-02-06T07:00");
        assertThrows(IllegalStateException.class, () -> service.calculate(car, List.of(time)));
        when(exemptions.findFirstByVehicleTypeAndValidFromLessThanEqualOrderByValidFromDescIdDesc(eq(CAR), any()))
                .thenReturn(Optional.of(new VehicleExemptionHistory(CAR, Instant.EPOCH, false)));
        assertThrows(IllegalStateException.class, () -> service.calculate(car, List.of(time)));
    }

    @Test
    void simulationReportsVehicleAndPassageCountIncludingDuplicates() {
        LocalDateTime time = LocalDateTime.parse("2024-02-06T07:00");
        when(vehicles.findByRegistrationNumber("ABC123")).thenReturn(Optional.of(car));
        when(periods.findAllByOrderByStartTimeAsc()).thenReturn(List.of(
                new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 18, Instant.EPOCH)));
        when(exemptions.findFirstByVehicleTypeAndValidFromLessThanEqualOrderByValidFromDescIdDesc(eq(CAR), any()))
                .thenReturn(Optional.of(new VehicleExemptionHistory(CAR, Instant.EPOCH, false)));
        when(limits.findFirstByEffectiveDateLessThanEqualOrderByEffectiveDateDesc(time.toLocalDate()))
                .thenReturn(Optional.of(new TollDailyLimitHistory(time.toLocalDate(), 60)));

        SimulationResult result = service.simulate("ABC123", List.of(time, time));
        assertEquals("ABC123", result.registrationNumber());
        assertEquals("CAR", result.vehicleType());
        assertEquals(2, result.passageCount());
        assertEquals(18, result.totalFee());
    }

    @Test
    void emptyCalculationProducesNoDaysAndZeroTotal() {
        Calculation result = service.calculate(car, List.of());
        assertEquals(List.of(), result.days());
        assertEquals(0, result.totalFee());
        verifyNoInteractions(exemptions, limits);
    }
}
