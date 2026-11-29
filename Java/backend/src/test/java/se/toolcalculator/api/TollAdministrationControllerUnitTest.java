package se.toolcalculator.api;

import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.api.TollAdministrationController.SettingsRequest;
import se.toolcalculator.api.TollAdministrationController.TollFeePeriodRequest;
import se.toolcalculator.api.TollAdministrationController.VehicleRequest;
import se.toolcalculator.api.TollAdministrationController.VehicleTypeExemptionRequest;
import se.toolcalculator.repository.entity.RegisteredVehicle;
import se.toolcalculator.repository.entity.TollFeePeriod;
import se.toolcalculator.repository.entity.VehicleTypeExemption;
import se.toolcalculator.service.TollAdministrationService;

import java.time.Instant;
import java.time.LocalTime;
import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.mockito.Mockito.mock;
import static org.mockito.Mockito.when;
import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static se.toolcalculator.domain.VehicleType.CAR;

@ExtendWith(MockitoExtension.class)
class TollAdministrationControllerUnitTest {
    @Mock private TollAdministrationService service;
    private TollAdministrationController controller;

    @BeforeEach
    void setUp() {
        controller = new TollAdministrationController(service);
    }

    @Test
    void returnsSettingsAndRejectsMissingRequest() {
        when(service.getMaxDailyFee()).thenReturn(60);
        when(service.updateMaxDailyFee(25)).thenReturn(25);
        assertEquals(60, controller.getSettings().maxDailyFee());
        assertEquals(25, controller.updateSettings(new SettingsRequest(25)).maxDailyFee());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> controller.updateSettings(null)).getStatusCode());
    }

    @Test
    void mapsCreatedListedAndArchivedPeriods() {
        LocalTime start = LocalTime.of(7, 0);
        LocalTime end = LocalTime.of(8, 0);
        TollFeePeriod period = new TollFeePeriod(start, end, 18, Instant.EPOCH);
        when(service.createPeriod(start, end, 18)).thenReturn(period);
        when(service.getPeriods()).thenReturn(List.of(period));
        when(service.archivePeriod(1L)).thenReturn(period);
        assertEquals(18, controller.createPeriod(new TollFeePeriodRequest(start, end, 18)).fee());
        assertEquals(start, controller.getPeriods().get(0).startTime());
        assertEquals(end, controller.archivePeriod(1L).stopTime());
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class, () -> controller.createPeriod(null)).getStatusCode());
    }

    @Test
    void mapsVehiclesAndExemptionsAndHandlesInvalidVehicle() {
        RegisteredVehicle car = new RegisteredVehicle("ABC123", CAR);
        VehicleTypeExemption exemption = mock(VehicleTypeExemption.class);
        when(exemption.getVehicleType()).thenReturn(CAR);
        when(exemption.isTollFree()).thenReturn(true);
        when(service.getVehicles()).thenReturn(List.of(car));
        when(service.registerVehicle("ABC123", "CAR")).thenReturn(car);
        when(service.getVehicleTypeExemptions()).thenReturn(List.of(exemption));
        when(service.updateVehicleTypeExemption("CAR", true)).thenReturn(exemption);
        assertEquals("ABC123", controller.getVehicles().get(0).registrationNumber());
        assertEquals(CAR, controller.registerVehicle(new VehicleRequest("ABC123", "CAR")).vehicleType());
        assertEquals(CAR, controller.getVehicleTypeExemptions().get(0).vehicleType());
        assertEquals(true, controller.updateVehicleTypeExemption("CAR", new VehicleTypeExemptionRequest(true)).tollFree());
        when(service.registerVehicle("BAD", "CAR")).thenThrow(new IllegalArgumentException("Invalid"));
        assertEquals(BAD_REQUEST, assertThrows(ResponseStatusException.class,
                () -> controller.registerVehicle(new VehicleRequest("BAD", "CAR"))).getStatusCode());
    }
}
