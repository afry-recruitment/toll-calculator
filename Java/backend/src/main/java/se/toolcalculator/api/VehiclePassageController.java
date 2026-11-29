package se.toolcalculator.api;

import jakarta.validation.Valid;
import jakarta.validation.constraints.NotNull;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.bind.annotation.DeleteMapping;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.ResponseStatus;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.persistence.entity.RegisteredVehicle;
import se.toolcalculator.persistence.RegisteredVehicleRepository;
import se.toolcalculator.persistence.entity.VehiclePassage;
import se.toolcalculator.persistence.VehiclePassageRepository;
import se.toolcalculator.service.TrafficSimulationService;
import se.toolcalculator.service.TrafficSimulationService.Calculation;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.YearMonth;
import java.time.format.DateTimeParseException;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.List;

import static org.springframework.http.HttpStatus.BAD_REQUEST;
import static org.springframework.http.HttpStatus.NOT_FOUND;
import static org.springframework.http.HttpStatus.NO_CONTENT;

@RestController
@RequestMapping("/api/vehicles/{vehicleId}/passages")
public class VehiclePassageController {
    private final RegisteredVehicleRepository vehicles;
    private final VehiclePassageRepository passages;
    private final TrafficSimulationService simulation;

    public VehiclePassageController(RegisteredVehicleRepository vehicles, VehiclePassageRepository passages,
                                    TrafficSimulationService simulation) {
        this.vehicles = vehicles;
        this.passages = passages;
        this.simulation = simulation;
    }

    @GetMapping("/summary")
    @Transactional(readOnly = true)
    public MonthlySummary summary(@PathVariable Long vehicleId, @RequestParam String month) {
        YearMonth selected;
        try {
            if (!month.matches("\\d{4}-\\d{2}")) throw new DateTimeParseException("Invalid month", month, 0);
            selected = YearMonth.parse(month);
            if (selected.getYear() < 1900) throw new DateTimeParseException("Invalid year", month, 0);
        } catch (DateTimeParseException exception) {
            throw new ResponseStatusException(BAD_REQUEST, "Month must be YYYY-MM, from 1900 onwards.");
        }
        RegisteredVehicle registeredVehicle = vehicle(vehicleId);
        List<VehiclePassage> saved = passages
                .findByVehicleIdAndPassageTimeGreaterThanEqualAndPassageTimeLessThanOrderByPassageTimeAscIdAsc(
                        vehicleId, selected.atDay(1).atStartOfDay(), selected.plusMonths(1).atDay(1).atStartOfDay());
        Calculation calculation = simulation.calculate(registeredVehicle,
                saved.stream().map(VehiclePassage::getPassageTime).toList());
        Map<LocalDateTime, Integer> fees = new LinkedHashMap<>();
        calculation.days().forEach(day -> day.passages().forEach(passage -> fees.put(passage.passageTime(), passage.fee())));
        Map<LocalDate, List<PassageWithFee>> byDay = new LinkedHashMap<>();
        for (VehiclePassage passage : saved) {
            byDay.computeIfAbsent(passage.getPassageTime().toLocalDate(), ignored -> new ArrayList<>())
                    .add(new PassageWithFee(passage.getId(), passage.getPassageTime(), fees.get(passage.getPassageTime())));
        }
        List<DailySummary> days = calculation.days().stream()
                .map(day -> new DailySummary(day.date(), day.totalFee(), byDay.get(day.date())))
                .toList();
        return new MonthlySummary(month, calculation.totalFee(), days);
    }

    @GetMapping
    @Transactional(readOnly = true)
    public List<PassageResponse> list(@PathVariable Long vehicleId) {
        vehicle(vehicleId);
        return passages.findByVehicleIdOrderByPassageTimeAscIdAsc(vehicleId).stream()
                .map(PassageResponse::from)
                .toList();
    }

    @PostMapping
    @Transactional
    public PassageResponse create(@PathVariable Long vehicleId, @Valid @RequestBody PassageRequest request) {
        return PassageResponse.from(passages.save(new VehiclePassage(vehicle(vehicleId), request.passageTime())));
    }

    @DeleteMapping("/{passageId}")
    @ResponseStatus(NO_CONTENT)
    @Transactional
    public void delete(@PathVariable Long vehicleId, @PathVariable Long passageId) {
        VehiclePassage passage = passages.findByIdAndVehicleId(passageId, vehicleId)
                .orElseThrow(() -> new ResponseStatusException(NOT_FOUND, "Passage not found."));
        passages.delete(passage);
    }

    private RegisteredVehicle vehicle(Long vehicleId) {
        return vehicles.findById(vehicleId)
                .orElseThrow(() -> new ResponseStatusException(NOT_FOUND, "Registered vehicle not found."));
    }

    public record PassageRequest(@NotNull LocalDateTime passageTime) {
    }

    public record PassageResponse(Long id, LocalDateTime passageTime) {
        static PassageResponse from(VehiclePassage passage) {
            return new PassageResponse(passage.getId(), passage.getPassageTime());
        }
    }

    public record PassageWithFee(Long id, LocalDateTime passageTime, int fee) {
    }

    public record DailySummary(LocalDate date, int totalFee, List<PassageWithFee> passages) {
    }

    public record MonthlySummary(String month, int totalFee, List<DailySummary> days) {
    }
}
