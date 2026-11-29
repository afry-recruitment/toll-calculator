package se.toolcalculator.service;

import org.springframework.stereotype.Service;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.TollCalculator;
import org.springframework.transaction.annotation.Transactional;
import se.toolcalculator.persistence.entity.RegisteredVehicle;
import se.toolcalculator.persistence.RegisteredVehicleRepository;
import se.toolcalculator.persistence.TollFeePeriodRepository;
import se.toolcalculator.persistence.entity.TollFeePeriod;
import se.toolcalculator.persistence.TollDailyLimitHistoryRepository;
import se.toolcalculator.persistence.VehicleExemptionHistoryRepository;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.ZoneId;
import java.util.Date;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.ArrayList;

import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.NOT_FOUND;

@Service
public class TrafficSimulationService {
    private static final ZoneId SWEDISH_TIME_ZONE = ZoneId.of("Europe/Stockholm");

    private final RegisteredVehicleRepository vehicleRepository;
    private final TollFeePeriodRepository periodRepository;
    private final TollDailyLimitHistoryRepository limitHistory;
    private final VehicleExemptionHistoryRepository exemptionHistory;
    private final TollCalculator tollCalculator = new TollCalculator();

    public TrafficSimulationService(
            RegisteredVehicleRepository vehicleRepository,
            TollFeePeriodRepository periodRepository,
            TollDailyLimitHistoryRepository limitHistory,
            VehicleExemptionHistoryRepository exemptionHistory) {
        this.vehicleRepository = vehicleRepository;
        this.periodRepository = periodRepository;
        this.limitHistory = limitHistory;
        this.exemptionHistory = exemptionHistory;
    }

    @Transactional(readOnly = true)
    public SimulationResult simulate(String registrationNumber, List<LocalDateTime> passageTimes) {
        RegisteredVehicle registeredVehicle = vehicleRepository.findByRegistrationNumber(registrationNumber)
                .orElseThrow(() -> new ResponseStatusException(NOT_FOUND, "Registered vehicle not found."));
        if (passageTimes == null || passageTimes.isEmpty()) {
            throw new ResponseStatusException(BAD_REQUEST, "At least one passage is required.");
        }
        Calculation calculation = calculate(registeredVehicle, passageTimes);
        return new SimulationResult(registeredVehicle.getRegistrationNumber(),
                registeredVehicle.getVehicleType().name(), passageTimes.size(), calculation.totalFee());
    }

    @Transactional(readOnly = true)
    public Calculation calculate(RegisteredVehicle registeredVehicle, List<LocalDateTime> passageTimes) {
        List<TollFeePeriod> periods = periodRepository.findAllByOrderByStartTimeAsc();

        Map<LocalDate, List<PassageFee>> passagesByDay = new TreeMap<>();
        for (LocalDateTime passageTime : passageTimes) {
            if (passageTime == null) {
                throw new ResponseStatusException(BAD_REQUEST, "Passage time cannot be empty.");
            }
            Date passage = Date.from(passageTime.atZone(SWEDISH_TIME_ZONE).toInstant());
            boolean tollFree = exemptionHistory
                    .findFirstByVehicleTypeAndValidFromLessThanEqualOrderByValidFromDescIdDesc(
                            registeredVehicle.getVehicleType(), passage.toInstant())
                    .orElseThrow(() -> new IllegalStateException("No exemption rule for "
                            + registeredVehicle.getVehicleType() + " at " + passage.toInstant()))
                    .isTollFree();
            int fee = tollCalculator.getTollFee(passage, tollFree, periods.stream()
                    .filter(period -> period.appliesAt(passage.toInstant()))
                    .map(TollFeePeriod::toRule)
                    .toList());
            passagesByDay.computeIfAbsent(passageTime.toLocalDate(), ignored -> new ArrayList<>())
                    .add(new PassageFee(passageTime, fee));
        }

        List<DayFee> days = passagesByDay.entrySet().stream()
                .map(day -> {
                    int maxDailyFee = limitHistory.findFirstByEffectiveDateLessThanEqualOrderByEffectiveDateDesc(day.getKey())
                            .orElseThrow(() -> new IllegalStateException("No daily limit for " + day.getKey()))
                            .getMaxDailyFee();
                    Map<Date, Integer> fees = new HashMap<>();
                    for (PassageFee passage : day.getValue()) {
                        fees.put(Date.from(passage.passageTime().atZone(SWEDISH_TIME_ZONE).toInstant()), passage.fee());
                    }
                    int total = tollCalculator.getTollFee(maxDailyFee, fees::get, fees.keySet().toArray(Date[]::new));
                    return new DayFee(day.getKey(), total, day.getValue());
                })
                .toList();
        return new Calculation(days, days.stream().mapToInt(DayFee::totalFee).sum());
    }

    public record PassageFee(LocalDateTime passageTime, int fee) {
    }

    public record DayFee(LocalDate date, int totalFee, List<PassageFee> passages) {
    }

    public record Calculation(List<DayFee> days, int totalFee) {
    }

    public record SimulationResult(String registrationNumber, String vehicleType, int passageCount, int totalFee) {
    }
}
