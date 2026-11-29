package se.toolcalculator.api;

import jakarta.validation.Valid;
import jakarta.validation.constraints.Min;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotNull;
import jakarta.validation.constraints.Pattern;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.PutMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.domain.VehicleType;
import se.toolcalculator.persistence.entity.RegisteredVehicle;
import se.toolcalculator.persistence.entity.TollFeePeriod;
import se.toolcalculator.persistence.entity.VehicleTypeExemption;
import se.toolcalculator.service.TollAdministrationService;

import java.time.LocalTime;
import java.time.Instant;
import java.util.List;

import static org.springframework.http.HttpStatus.BAD_REQUEST;

@RestController
@RequestMapping("/api")
public class TollAdministrationController {
    private final TollAdministrationService administrationService;

    public TollAdministrationController(TollAdministrationService administrationService) {
        this.administrationService = administrationService;
    }

    @GetMapping("/admin/settings")
    public SettingsResponse getSettings() {
        return new SettingsResponse(administrationService.getMaxDailyFee());
    }

    @PutMapping("/admin/settings")
    public SettingsResponse updateSettings(@Valid @RequestBody SettingsRequest request) {
        if (request == null) {
            throw new ResponseStatusException(BAD_REQUEST, "Settings are required.");
        }
        return new SettingsResponse(administrationService.updateMaxDailyFee(request.maxDailyFee()));
    }

    @GetMapping("/admin/toll-periods")
    public List<TollFeePeriodResponse> getPeriods() {
        return administrationService.getPeriods().stream()
                .map(TollFeePeriodResponse::from)
                .toList();
    }

    @PostMapping("/admin/toll-periods")
    public TollFeePeriodResponse createPeriod(@Valid @RequestBody TollFeePeriodRequest request) {
        if (request == null) {
            throw new ResponseStatusException(BAD_REQUEST, "Toll period is required.");
        }
        return TollFeePeriodResponse.from(administrationService.createPeriod(
                request.startTime(), request.stopTime(), request.fee()));
    }

    @PostMapping("/admin/toll-periods/{id}/archive")
    public TollFeePeriodResponse archivePeriod(@PathVariable Long id) {
        return TollFeePeriodResponse.from(administrationService.archivePeriod(id));
    }

    @GetMapping("/vehicles")
    public List<VehicleResponse> getVehicles() {
        return administrationService.getVehicles().stream()
                .map(VehicleResponse::from)
                .toList();
    }

    @GetMapping("/admin/vehicle-type-exemptions")
    public List<VehicleTypeExemptionResponse> getVehicleTypeExemptions() {
        return administrationService.getVehicleTypeExemptions().stream()
                .map(VehicleTypeExemptionResponse::from)
                .toList();
    }

    @PutMapping("/admin/vehicle-type-exemptions/{type}")
    public VehicleTypeExemptionResponse updateVehicleTypeExemption(
            @PathVariable String type, @Valid @RequestBody VehicleTypeExemptionRequest request) {
        return VehicleTypeExemptionResponse.from(
                administrationService.updateVehicleTypeExemption(type, request.tollFree()));
    }

    @PostMapping("/vehicles")
    public VehicleResponse registerVehicle(@Valid @RequestBody VehicleRequest request) {
        if (request == null) {
            throw new ResponseStatusException(BAD_REQUEST, "Vehicle is required.");
        }
        try {
            return VehicleResponse.from(administrationService.registerVehicle(
                    request.registrationNumber(), request.vehicleType()));
        } catch (IllegalArgumentException exception) {
            throw new ResponseStatusException(BAD_REQUEST, exception.getMessage());
        }
    }

    public record SettingsRequest(@NotNull @Min(0) Integer maxDailyFee) {
    }

    public record SettingsResponse(int maxDailyFee) {
    }

    public record TollFeePeriodRequest(
            @NotNull LocalTime startTime,
            @NotNull LocalTime stopTime,
            @NotNull @Min(0) Integer fee) {
    }

    public record TollFeePeriodResponse(Long id, LocalTime startTime, LocalTime stopTime, int fee,
                                        Instant createdAt, Instant validFrom, Instant archivedAt) {
        private static TollFeePeriodResponse from(TollFeePeriod period) {
            return new TollFeePeriodResponse(
                    period.getId(), period.getStartTime(), period.getStopTime(), period.getFee(),
                    period.getCreatedAt(), period.getValidFrom(), period.getArchivedAt());
        }
    }

    public record VehicleRequest(
            @NotNull @Pattern(regexp = "[A-Za-z0-9-]{2,12}") String registrationNumber,
            @NotBlank String vehicleType) {
    }

    public record VehicleTypeExemptionRequest(@NotNull Boolean tollFree) {
    }

    public record VehicleTypeExemptionResponse(VehicleType vehicleType, boolean tollFree) {
        private static VehicleTypeExemptionResponse from(VehicleTypeExemption exemption) {
            return new VehicleTypeExemptionResponse(exemption.getVehicleType(), exemption.isTollFree());
        }
    }

    public record VehicleResponse(Long id, String registrationNumber, VehicleType vehicleType) {
        private static VehicleResponse from(RegisteredVehicle vehicle) {
            return new VehicleResponse(
                    vehicle.getId(), vehicle.getRegistrationNumber(), vehicle.getVehicleType());
        }
    }
}
