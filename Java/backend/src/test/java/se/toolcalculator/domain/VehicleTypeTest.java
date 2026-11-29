package se.toolcalculator.domain;

import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.NullAndEmptySource;
import org.junit.jupiter.params.provider.ValueSource;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static se.toolcalculator.domain.VehicleType.CAR;
import static se.toolcalculator.domain.VehicleType.MOTORBIKE;

class VehicleTypeTest {
    @Test
    void parsesCaseAndWhitespaceIndependently() {
        assertEquals(CAR, VehicleType.from("  car "));
        assertEquals(MOTORBIKE, VehicleType.from("Motorbike"));
    }

    @ParameterizedTest
    @NullAndEmptySource
    @ValueSource(strings = {"  ", "truck", "car!"})
    void rejectsUnknownTypes(String value) {
        IllegalArgumentException error = assertThrows(IllegalArgumentException.class, () -> VehicleType.from(value));
        assertEquals("Unknown vehicle type: " + value, error.getMessage());
    }
}
