package se.toolcalculator.api;

import jakarta.validation.Valid;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.NotEmpty;
import jakarta.validation.constraints.NotNull;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.server.ResponseStatusException;
import se.toolcalculator.service.TrafficSimulationService;
import se.toolcalculator.service.TrafficSimulationService.SimulationResult;

import java.time.LocalDateTime;
import java.util.List;

import static org.springframework.http.HttpStatus.BAD_REQUEST;

@RestController
@RequestMapping("/api/traffic-simulation")
public class TrafficSimulationController {
    private final TrafficSimulationService simulationService;

    public TrafficSimulationController(TrafficSimulationService simulationService) {
        this.simulationService = simulationService;
    }

    @PostMapping
    public SimulationResult simulate(
            @Valid @RequestBody SimulationRequest request) {
        if (request == null) {
            throw new ResponseStatusException(BAD_REQUEST, "Simulation request is required.");
        }
        return simulationService.simulate(request.registrationNumber(), request.passageTimes());
    }

    public record SimulationRequest(
            @NotBlank String registrationNumber,
            @NotEmpty List<@NotNull LocalDateTime> passageTimes) {
    }
}
