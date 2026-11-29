package se.toolcalculator.service;

import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.domain.TollFeePeriodRule;
import se.toolcalculator.domain.VehicleType;
import se.toolcalculator.persistence.entity.RegisteredVehicle;
import se.toolcalculator.persistence.RegisteredVehicleRepository;
import se.toolcalculator.persistence.entity.TollFeePeriod;
import se.toolcalculator.persistence.TollFeePeriodRepository;
import se.toolcalculator.persistence.entity.TollSettings;
import se.toolcalculator.persistence.TollSettingsRepository;
import se.toolcalculator.persistence.entity.VehicleTypeExemption;
import se.toolcalculator.persistence.VehicleTypeExemptionRepository;
import se.toolcalculator.persistence.entity.TollDailyLimitHistory;
import se.toolcalculator.persistence.TollDailyLimitHistoryRepository;
import se.toolcalculator.persistence.entity.VehicleExemptionHistory;
import se.toolcalculator.persistence.VehicleExemptionHistoryRepository;

import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.ZoneId;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.regex.Pattern;

import static java.time.temporal.ChronoUnit.MICROS;
import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.CONFLICT;
import static org.springframework.http.HttpStatus.NOT_FOUND;

@Service
public class TollAdministrationService {
    private static final Pattern REGISTRATION_NUMBER = Pattern.compile("[A-Z0-9-]{2,12}");

    private final TollFeePeriodRepository periodRepository;
    private final TollSettingsRepository settingsRepository;
    private final RegisteredVehicleRepository vehicleRepository;
    private final VehicleTypeExemptionRepository exemptionRepository;
    private final TollDailyLimitHistoryRepository limitHistory;
    private final VehicleExemptionHistoryRepository exemptionHistory;

    public TollAdministrationService(
            TollFeePeriodRepository periodRepository,
            TollSettingsRepository settingsRepository,
            RegisteredVehicleRepository vehicleRepository,
            VehicleTypeExemptionRepository exemptionRepository,
            TollDailyLimitHistoryRepository limitHistory,
            VehicleExemptionHistoryRepository exemptionHistory) {
        this.periodRepository = periodRepository;
        this.settingsRepository = settingsRepository;
        this.vehicleRepository = vehicleRepository;
        this.exemptionRepository = exemptionRepository;
        this.limitHistory = limitHistory;
        this.exemptionHistory = exemptionHistory;
    }

    public List<VehicleTypeExemption> getVehicleTypeExemptions() {
        return Arrays.stream(VehicleType.values())
                .map(this::vehicleTypeExemption)
                .toList();
    }

    @Transactional
    public VehicleTypeExemption updateVehicleTypeExemption(String type, boolean tollFree) {
        lockSettings();
        VehicleType vehicleType;
        try {
            vehicleType = VehicleType.from(type);
        } catch (IllegalArgumentException exception) {
            throw badRequest(exception.getMessage());
        }
        VehicleTypeExemption exemption = vehicleTypeExemption(vehicleType);
        if (exemption.isTollFree() != tollFree) {
            exemptionHistory.save(new VehicleExemptionHistory(vehicleType, now(), tollFree));
        }
        exemption.setTollFree(tollFree);
        return exemptionRepository.save(exemption);
    }

    private VehicleTypeExemption vehicleTypeExemption(VehicleType type) {
        return exemptionRepository.findById(type)
                .orElseThrow(() -> new IllegalStateException("Vehicle type exemption is missing: " + type));
    }

    public int getMaxDailyFee() {
        return settings().getMaxDailyFee();
    }

    @Transactional
    public int updateMaxDailyFee(int maxDailyFee) {
        if (maxDailyFee < 0) {
            throw badRequest("Max daily fee cannot be negative.");
        }
        TollSettings settings = lockSettings();
        LocalDate effectiveDate = LocalDate.now(ZoneId.of("Europe/Stockholm")).plusDays(1);
        limitHistory.save(new TollDailyLimitHistory(effectiveDate, maxDailyFee));
        settings.setMaxDailyFee(maxDailyFee);
        return settingsRepository.save(settings).getMaxDailyFee();
    }

    public List<TollFeePeriod> getPeriods() {
        return periodRepository.findAllByOrderByStartTimeAsc();
    }

    @Transactional
    public TollFeePeriod createPeriod(LocalTime startTime, LocalTime stopTime, int fee) {
        lockSettings();
        validatePeriod(startTime, stopTime, fee);
        validateNoOverlap(startTime, stopTime);
        return periodRepository.save(new TollFeePeriod(startTime, stopTime, fee, now()));
    }

    @Transactional
    public TollFeePeriod archivePeriod(Long id) {
        lockSettings();
        TollFeePeriod period = periodRepository.findById(id)
                .orElseThrow(() -> new ResponseStatusException(NOT_FOUND, "Toll period not found."));
        if (period.getArchivedAt() != null) {
            throw new ResponseStatusException(CONFLICT, "Toll period is already archived.");
        }
        period.archive(now());
        return periodRepository.save(period);
    }

    public List<RegisteredVehicle> getVehicles() {
        return vehicleRepository.findAll().stream()
                .sorted((first, second) -> first.getRegistrationNumber().compareTo(second.getRegistrationNumber()))
                .toList();
    }

    @Transactional
    public RegisteredVehicle registerVehicle(String registrationNumber, String vehicleType) {
        String normalizedRegistration = registrationNumber == null
                ? ""
                : registrationNumber.trim().toUpperCase(Locale.ROOT);
        if (!REGISTRATION_NUMBER.matcher(normalizedRegistration).matches()) {
            throw badRequest("Registration number must contain 2-12 letters, digits, or hyphens.");
        }
        VehicleType type;
        try {
            type = VehicleType.from(vehicleType);
        } catch (IllegalArgumentException exception) {
            throw badRequest(exception.getMessage());
        }
        if (vehicleRepository.existsByRegistrationNumber(normalizedRegistration)) {
            throw new ResponseStatusException(CONFLICT, "Registration number is already registered.");
        }
        return vehicleRepository.save(new RegisteredVehicle(normalizedRegistration, type));
    }

    private TollSettings settings() {
        return settingsRepository.findById(1L)
                .orElseThrow(() -> new IllegalStateException("Toll settings have not been initialized."));
    }

    private TollSettings lockSettings() {
        return settingsRepository.lockSettings()
                .orElseThrow(() -> new IllegalStateException("Toll settings have not been initialized."));
    }

    private Instant now() {
        return Instant.now().truncatedTo(MICROS);
    }

    private void validatePeriod(LocalTime startTime, LocalTime stopTime, int fee) {
        try {
            new TollFeePeriodRule(startTime, stopTime, fee);
        } catch (IllegalArgumentException exception) {
            throw badRequest(exception.getMessage());
        }
    }

    private void validateNoOverlap(LocalTime startTime, LocalTime stopTime) {
        boolean overlaps = periodRepository.findByArchivedAtIsNullOrderByStartTimeAsc().stream()
                .anyMatch(period -> startTime.isBefore(period.getStopTime())
                        && stopTime.isAfter(period.getStartTime()));
        if (overlaps) {
            throw badRequest("Toll periods cannot overlap.");
        }
    }

    private ResponseStatusException badRequest(String message) {
        return new ResponseStatusException(BAD_REQUEST, message);
    }
}
