package se.toolcalculator.service;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.ArgumentCaptor;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.test.util.ReflectionTestUtils;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.domain.VehicleType;
import se.toolcalculator.repository.RegisteredVehicleRepository;
import se.toolcalculator.repository.TollDailyLimitHistoryRepository;
import se.toolcalculator.repository.TollFeePeriodRepository;
import se.toolcalculator.repository.TollSettingsRepository;
import se.toolcalculator.repository.VehicleExemptionHistoryRepository;
import se.toolcalculator.repository.VehicleTypeExemptionRepository;
import se.toolcalculator.repository.entity.RegisteredVehicle;
import se.toolcalculator.repository.entity.TollDailyLimitHistory;
import se.toolcalculator.repository.entity.TollFeePeriod;
import se.toolcalculator.repository.entity.TollSettings;
import se.toolcalculator.repository.entity.VehicleExemptionHistory;
import se.toolcalculator.repository.entity.VehicleTypeExemption;

import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.ZoneId;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.mockito.ArgumentMatchers.any;
import static org.mockito.Mockito.never;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.verify;
import static org.mockito.Mockito.when;
import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.CONFLICT;
import static org.springframework.http.HttpStatus.NOT_FOUND;
import static se.toolcalculator.domain.VehicleType.CAR;

@ExtendWith(MockitoExtension.class)
class TollAdministrationServiceTest {
    @Mock private TollFeePeriodRepository periods;
    @Mock private TollSettingsRepository settings;
    @Mock private RegisteredVehicleRepository vehicles;
    @Mock private VehicleTypeExemptionRepository exemptions;
    @Mock private TollDailyLimitHistoryRepository limits;
    @Mock private VehicleExemptionHistoryRepository history;
    private TollAdministrationService service;

    @BeforeEach
    void setUp() {
        service = new TollAdministrationService(periods, settings, vehicles, exemptions, limits, history);
    }

    @Test
    void validatesAndNormalizesVehicleRegistration() {
        when(vehicles.save(any(RegisteredVehicle.class))).thenAnswer(invocation -> invocation.getArgument(0));
        RegisteredVehicle vehicle = service.registerVehicle(" abc-123 ", "car");
        assertEquals("ABC-123", vehicle.getRegistrationNumber());
        assertEquals(CAR, vehicle.getVehicleType());
        when(vehicles.existsByRegistrationNumber("ABC-123")).thenReturn(true);
        assertEquals(CONFLICT, assertThrows(ResponseStatusException.class,
                () -> service.registerVehicle("abc-123", "CAR")).getStatusCode());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.registerVehicle("!", "CAR")).getStatusCode());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.registerVehicle("ABC123", "unknown")).getStatusCode());
    }

    @Test
    void validatesPeriodsAndAllowsAdjacentPeriods() {
        when(settings.lockSettings()).thenReturn(Optional.of(new TollSettings(60)));
        when(periods.findByArchivedAtIsNullOrderByStartTimeAsc()).thenReturn(List.of(
                new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 18, Instant.EPOCH)));
        when(periods.save(any(TollFeePeriod.class))).thenAnswer(invocation -> invocation.getArgument(0));

        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.createPeriod(LocalTime.of(7, 30), LocalTime.of(8, 30), 8)).getStatusCode());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.createPeriod(LocalTime.of(9, 0), LocalTime.of(9, 0), 8)).getStatusCode());
        TollFeePeriod saved = service.createPeriod(LocalTime.of(8, 0), LocalTime.of(9, 0), 8);
        assertEquals(8, saved.getFee());
        assertNotNull(saved.getCreatedAt());
    }

    @Test
    void archiveRejectsMissingAndAlreadyArchivedPeriods() {
        when(settings.lockSettings()).thenReturn(Optional.of(new TollSettings(60)));
        assertEquals(NOT_FOUND, assertThrows(ResponseStatusException.class, () -> service.archivePeriod(1L)).getStatusCode());
        TollFeePeriod period = new TollFeePeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 18, Instant.EPOCH);
        when(periods.findById(1L)).thenReturn(Optional.of(period));
        when(periods.save(period)).thenReturn(period);
        assertNotNull(service.archivePeriod(1L).getArchivedAt());
        assertEquals(CONFLICT, assertThrows(ResponseStatusException.class, () -> service.archivePeriod(1L)).getStatusCode());
    }

    @Test
    void updatesDailyLimitFromNextSwedishDay() {
        when(settings.lockSettings()).thenReturn(Optional.of(new TollSettings(60)));
        when(settings.save(any(TollSettings.class))).thenAnswer(invocation -> invocation.getArgument(0));
        LocalDate before = LocalDate.now(ZoneId.of("Europe/Stockholm")).plusDays(1);
        assertEquals(25, service.updateMaxDailyFee(25));
        LocalDate after = LocalDate.now(ZoneId.of("Europe/Stockholm")).plusDays(1);
        ArgumentCaptor<TollDailyLimitHistory> saved = ArgumentCaptor.forClass(TollDailyLimitHistory.class);
        verify(limits).save(saved.capture());
        assertEquals(25, saved.getValue().getMaxDailyFee());
        LocalDate effective = (LocalDate) ReflectionTestUtils.getField(saved.getValue(), "effectiveDate");
        assertTrue(effective.equals(before) || effective.equals(after));
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> service.updateMaxDailyFee(-1)).getStatusCode());
    }

    @Test
    void recordsExemptionChangesButNotUnchangedValues() {
        VehicleTypeExemption exemption = mock(VehicleTypeExemption.class);
        when(settings.lockSettings()).thenReturn(Optional.of(new TollSettings(60)));
        when(exemptions.findById(CAR)).thenReturn(Optional.of(exemption));
        when(exemptions.save(exemption)).thenReturn(exemption);
        service.updateVehicleTypeExemption("CAR", false);
        verify(history, never()).save(any(VehicleExemptionHistory.class));
        service.updateVehicleTypeExemption("car", true);
        verify(history).save(any(VehicleExemptionHistory.class));
        verify(exemption).setTollFree(true);
    }

    @Test
    void reportsMissingSettingsAndSortsVehicles() {
        assertThrows(IllegalStateException.class, service::getMaxDailyFee);
        assertThrows(IllegalStateException.class,
                () -> service.createPeriod(LocalTime.of(7, 0), LocalTime.of(8, 0), 10));
        when(vehicles.findAll()).thenReturn(List.of(new RegisteredVehicle("ZZZ", CAR), new RegisteredVehicle("AAA", CAR)));
        assertEquals(List.of("AAA", "ZZZ"), service.getVehicles().stream().map(RegisteredVehicle::getRegistrationNumber).toList());
    }

    @Test
    void retrievesAllVehicleExemptionsAndFailsWhenOneIsMissing() {
        for (VehicleType type : VehicleType.values()) {
            when(exemptions.findById(type)).thenReturn(Optional.of(mock(VehicleTypeExemption.class)));
        }
        assertEquals(VehicleType.values().length, service.getVehicleTypeExemptions().size());
        when(exemptions.findById(CAR)).thenReturn(Optional.empty());
        assertThrows(IllegalStateException.class, service::getVehicleTypeExemptions);
    }
}
