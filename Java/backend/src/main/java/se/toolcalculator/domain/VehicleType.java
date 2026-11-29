package se.toolcalculator.domain;

import java.util.Locale;

public enum VehicleType {
    CAR,
    MOTORBIKE,
    TRACTOR,
    EMERGENCY,
    DIPLOMAT,
    FOREIGN,
    MILITARY;

    public static VehicleType from(String value) {
        try {
            return VehicleType.valueOf(value.trim().toUpperCase(Locale.ROOT));
        } catch (IllegalArgumentException | NullPointerException exception) {
            throw new IllegalArgumentException("Unknown vehicle type: " + value);
        }
    }
}
